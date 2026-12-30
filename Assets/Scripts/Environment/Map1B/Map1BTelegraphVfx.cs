using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Refined Indie Pixel-Art &amp; Soft-Glow Additive VFX Suite for Map 1B (Sword Glade).
    /// Art Direction Palette (Sea of Stars / Eastward / CrossCode harmony):
    /// - Void / Danger: Deep bruised indigo-plum (#1A0B24), dusty obsidian violet (#4C2468),
    ///   muted amethyst (#7A46A8), muted ember crimson (#B8253E), thin pale-rose edge (#FF6B81).
    /// - Sacred / Sanctuary: Warm antique gold (#F2CA6B), celadon jade (#6FD6B3), soft cream starlight (#F8F4E3).
    /// 3-Layer Formula:
    ///   (1) Grounded low-opacity contact shadow/scorch/etched rune in grass,
    ///   (2) Crisp pixel-art or tapered organic silhouette texture,
    ///   (3) Delicate Soft-Additive glow accent (alpha 0.35-0.75) with smooth fade-in/out.
    /// Strictly Unity 6.3 LTS safe: zero ??/??= on UnityEngine.Object, TwoConstants on all 9 ParticleSystem axes.
    /// </summary>
    public static class Map1BTelegraphVfx
    {
        // Refined Art-Direction Palette
        public static readonly Color VoidIndigo = new Color(0.102f, 0.043f, 0.141f, 1f);      // #1A0B24
        public static readonly Color VoidPlum = new Color(0.298f, 0.141f, 0.408f, 1f);        // #4C2468
        public static readonly Color VoidAmethyst = new Color(0.478f, 0.275f, 0.659f, 1f);    // #7A46A8
        public static readonly Color EmberCrimson = new Color(0.478f, 0.118f, 0.212f, 1f);    // #7A1E36 deep wine-crimson body
        public static readonly Color PaleRoseEdge = new Color(0.820f, 0.302f, 0.388f, 1f);    // #D14D63 crisp thin muted-ember rim
        public static readonly Color AntiqueGold = new Color(0.949f, 0.792f, 0.420f, 1f);     // #F2CA6B
        public static readonly Color CeladonJade = new Color(0.435f, 0.839f, 0.702f, 1f);     // #6FD6B3
        public static readonly Color CreamStarlight = new Color(0.973f, 0.957f, 0.890f, 1f);  // #F8F4E3

        // Semantic compatibility aliases
        public static readonly Color DangerCrimson = EmberCrimson;
        public static readonly Color DangerVoidPurple = VoidAmethyst;
        public static readonly Color ObjectiveCyan = CeladonJade;
        public static readonly Color PurifyEmerald = CeladonJade;
        public static readonly Color PurifyGold = AntiqueGold;

        private static Material _unlitSpriteMat;
        private static Material _softAdditiveMat;
        private static Material _chainLineMat;
        private static readonly Dictionary<long, Material> _texturedParticleMats = new Dictionary<long, Material>();
        private static Texture2D _fallbackSoftOrbTex;

        private static Sprite _fallbackRuneRing;
        private static Sprite _radialFillSprite;
        private static Sprite _hollowRingSprite;
        private static Sprite _windLaneSprite;
        private static Sprite _crackDecalSprite;
        private static Sprite _sparkSprite;
        private static Sprite _softDiscSprite;
        private static Sprite _runeBoundaryLineSprite;
        private static Sprite _glyphGateSprite;
        private static Sprite _tensionSegSprite;
        private static Sprite _chainShardSprite;
        private static Sprite _timingBarFrameSprite;
        private static Sprite _timingBarFillSprite;
        private static Sprite _timingDiamondCursorSprite;

        private static readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private static readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private static readonly List<Material> _ownedMaterials = new List<Material>();
        private static readonly List<GameObject> _activeObjects = new List<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _unlitSpriteMat = null;
            _softAdditiveMat = null;
            _chainLineMat = null;
            _texturedParticleMats.Clear();
            _fallbackSoftOrbTex = null;
            _fallbackRuneRing = null;
            _radialFillSprite = null;
            _hollowRingSprite = null;
            _windLaneSprite = null;
            _crackDecalSprite = null;
            _sparkSprite = null;
            _softDiscSprite = null;
            _runeBoundaryLineSprite = null;
            _glyphGateSprite = null;
            _tensionSegSprite = null;
            _chainShardSprite = null;
            _timingBarFrameSprite = null;
            _timingBarFillSprite = null;
            _timingDiamondCursorSprite = null;
            _ownedTextures.Clear();
            _ownedSprites.Clear();
            _ownedMaterials.Clear();
            _activeObjects.Clear();
        }

        private static Shader FindUrp2DUnlitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Sprites/Default");
            return s;
        }

        private static Shader FindSoftAdditiveShader()
        {
            Shader s = Shader.Find("ThungLungVanMoc/2D/Map1B_SoftAdditiveVfx");
            if (s == null) s = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle");
            if (s == null) s = FindUrp2DUnlitShader();
            return s;
        }

        public static Material UnlitMat
        {
            get
            {
                if (_unlitSpriteMat == null)
                {
                    Shader s = FindUrp2DUnlitShader();
                    if (s != null)
                    {
                        _unlitSpriteMat = new Material(s);
                        _ownedMaterials.Add(_unlitSpriteMat);
                    }
                }
                return _unlitSpriteMat;
            }
        }

        public static Material SoftAdditiveMat
        {
            get
            {
                if (_softAdditiveMat == null)
                {
                    Shader s = FindSoftAdditiveShader();
                    if (s != null)
                    {
                        _softAdditiveMat = new Material(s);
                        if (_softAdditiveMat.HasProperty("_GlowGain"))
                            _softAdditiveMat.SetFloat("_GlowGain", 1.05f);
                        if (_softAdditiveMat.HasProperty("_HdrGain"))
                            _softAdditiveMat.SetFloat("_HdrGain", 1.05f);
                        _ownedMaterials.Add(_softAdditiveMat);
                    }
                }
                return _softAdditiveMat != null ? _softAdditiveMat : UnlitMat;
            }
        }

        public static Material GetChainLineMaterial(Map1BSwordGladeAssetLibrary lib)
        {
            Texture2D tex = (lib != null && lib.vfxVoidChainLink != null) ? lib.vfxVoidChainLink.texture : null;
            if (_chainLineMat != null && (_chainLineMat.mainTexture == tex || tex == null))
                return _chainLineMat;

            Shader s = FindUrp2DUnlitShader();
            if (s == null) return UnlitMat;
            _chainLineMat = new Material(s);
            if (tex != null) _chainLineMat.mainTexture = tex;
            _ownedMaterials.Add(_chainLineMat);
            return _chainLineMat;
        }

        public static Material GetStarParticleMaterial(Map1BSwordGladeAssetLibrary lib)
        {
            Texture2D tex = (lib != null && lib.vfxMoteStar != null) ? lib.vfxMoteStar.texture : null;
            if (tex == null && lib != null && lib.vfxSoftSparkDiamond != null) tex = lib.vfxSoftSparkDiamond.texture;
            return GetOrCreateParticleMaterial(tex, additive: true);
        }

        public static Material GetSoftSparkParticleMaterial(Map1BSwordGladeAssetLibrary lib)
        {
            Texture2D tex = (lib != null && lib.vfxSoftSparkDiamond != null) ? lib.vfxSoftSparkDiamond.texture : null;
            if (tex == null && lib != null && lib.vfxMoteStar != null) tex = lib.vfxMoteStar.texture;
            return GetOrCreateParticleMaterial(tex, additive: true);
        }

        public static Material GetPetalParticleMaterial(Map1BSwordGladeAssetLibrary lib)
        {
            Texture2D tex = (lib != null && lib.vfxSacredPetal != null) ? lib.vfxSacredPetal.texture : null;
            return GetOrCreateParticleMaterial(tex, additive: false);
        }

        public static Material GetMistWispParticleMaterial(Map1BSwordGladeAssetLibrary lib)
        {
            Texture2D tex = (lib != null && lib.vfxVoidMistWisp != null) ? lib.vfxVoidMistWisp.texture : null;
            return GetOrCreateParticleMaterial(tex, additive: false);
        }

        public static Material GetPebbleParticleMaterial(Map1BSwordGladeAssetLibrary lib)
        {
            Texture2D tex = (lib != null && lib.vfxStonePebble != null) ? lib.vfxStonePebble.texture : null;
            return GetOrCreateParticleMaterial(tex, additive: false);
        }

        private static Material GetOrCreateParticleMaterial(Texture2D tex, bool additive)
        {
            if (tex == null) tex = GetFallbackSoftOrbTexture();
            long key = ((long)(tex != null ? tex.GetInstanceID() : 0) << 1) | (additive ? 1L : 0L);
            if (_texturedParticleMats.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader s = additive ? FindSoftAdditiveShader() : FindUrp2DUnlitShader();
            if (s == null) return UnlitMat;
            Material m = new Material(s);
            m.mainTexture = tex;
            if (additive)
            {
                if (m.HasProperty("_GlowGain")) m.SetFloat("_GlowGain", 1.05f);
                if (m.HasProperty("_HdrGain")) m.SetFloat("_HdrGain", 1.05f);
            }
            _texturedParticleMats[key] = m;
            _ownedMaterials.Add(m);
            return m;
        }

        private static Texture2D GetFallbackSoftOrbTexture()
        {
            if (_fallbackSoftOrbTex != null) return _fallbackSoftOrbTex;
            const int sz = 32;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color[] cols = new Color[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.85f);
                    cols[y * sz + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            _fallbackSoftOrbTex = tex;
            _ownedTextures.Add(tex);
            return tex;
        }

        public static void RegisterActive(GameObject go)
        {
            if (go != null) _activeObjects.Add(go);
        }

        public static void UnregisterActive(GameObject go)
        {
            if (go != null) _activeObjects.Remove(go);
        }

        public static void CancelAllActive()
        {
            for (int i = _activeObjects.Count - 1; i >= 0; i--)
            {
                GameObject go = _activeObjects[i];
                if (go != null) UnityEngine.Object.Destroy(go);
            }
            _activeObjects.Clear();
        }

        public static Sprite GetRuneRingSprite(Map1BSwordGladeAssetLibrary lib)
        {
            if (lib != null && lib.bossRuneRingSprite != null) return lib.bossRuneRingSprite;
            if (_fallbackRuneRing == null) _fallbackRuneRing = BuildEtchedRuneRingSprite(128);
            return _fallbackRuneRing;
        }

        public static Sprite GetRitualRingCrispSprite(Map1BSwordGladeAssetLibrary lib)
        {
            if (lib != null && lib.vfxRitualRingCrisp != null) return lib.vfxRitualRingCrisp;
            return GetHollowRingSprite();
        }

        public static Sprite GetRitualTargetRingSprite(Map1BSwordGladeAssetLibrary lib)
        {
            if (lib != null && lib.vfxRitualTargetRing != null) return lib.vfxRitualTargetRing;
            return GetRuneRingSprite(lib);
        }

        public static Sprite GetVoidShockwaveRingSprite(Map1BSwordGladeAssetLibrary lib)
        {
            if (lib != null && lib.vfxVoidShockwaveRing != null) return lib.vfxVoidShockwaveRing;
            return GetHollowRingSprite();
        }

        public static Sprite GetRadialFillSprite()
        {
            if (_radialFillSprite == null) _radialFillSprite = BuildRadialFillSprite(128);
            return _radialFillSprite;
        }

        public static Sprite GetHollowRingSprite()
        {
            if (_hollowRingSprite == null) _hollowRingSprite = BuildHollowRingSprite(256);
            return _hollowRingSprite;
        }

        public static Sprite GetWindLaneSprite()
        {
            if (_windLaneSprite == null) _windLaneSprite = BuildWindCurrentLaneSprite(128, 48);
            return _windLaneSprite;
        }

        public static Sprite GetCrackDecalSprite()
        {
            if (_crackDecalSprite == null) _crackDecalSprite = BuildCrackDecalSprite(96);
            return _crackDecalSprite;
        }

        public static Sprite GetSparkSprite()
        {
            if (_sparkSprite == null) _sparkSprite = BuildSparkSprite(16);
            return _sparkSprite;
        }

        public static Sprite GetSoftDiscSprite()
        {
            if (_softDiscSprite == null) _softDiscSprite = BuildSoftDiscSprite(64);
            return _softDiscSprite;
        }

        public static Sprite GetRuneBoundaryLineSprite()
        {
            if (_runeBoundaryLineSprite == null) _runeBoundaryLineSprite = BuildRuneBoundaryLineSprite(128, 24);
            return _runeBoundaryLineSprite;
        }

        public static Sprite GetGlyphGateSprite()
        {
            if (_glyphGateSprite == null) _glyphGateSprite = BuildGlyphGateSprite(128);
            return _glyphGateSprite;
        }

        public static Sprite GetTensionSegSprite()
        {
            if (_tensionSegSprite == null) _tensionSegSprite = BuildTensionSegSprite(32, 16);
            return _tensionSegSprite;
        }

        public static Sprite GetChainShardSprite()
        {
            if (_chainShardSprite == null) _chainShardSprite = BuildChainShardSprite(20);
            return _chainShardSprite;
        }

        public static Sprite GetTimingBarFrameSprite()
        {
            if (_timingBarFrameSprite == null) _timingBarFrameSprite = BuildTimingBarFrameSprite(220, 28);
            return _timingBarFrameSprite;
        }

        public static Sprite GetTimingBarFillSprite()
        {
            if (_timingBarFillSprite == null) _timingBarFillSprite = BuildSolidSoftRectSprite(32, 16);
            return _timingBarFillSprite;
        }

        public static Sprite GetTimingDiamondCursorSprite()
        {
            if (_timingDiamondCursorSprite == null) _timingDiamondCursorSprite = BuildTimingDiamondCursorSprite(32, 44);
            return _timingDiamondCursorSprite;
        }

        private static Sprite BuildTimingBarFrameSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            Color outerInk = new Color(0.09f, 0.06f, 0.05f, 0.98f);
            Color goldHi = new Color(0.949f, 0.792f, 0.420f, 1.00f);   // #F2CA6B antique-gold highlight matching Nấc 1/3 & 3/3
            Color goldMid = new Color(0.765f, 0.592f, 0.275f, 1.00f);  // warm antique gold body
            Color goldLo = new Color(0.545f, 0.396f, 0.180f, 1.00f);   // shaded lower gold bevel
            Color trackDark = new Color(0.11f, 0.075f, 0.055f, 0.94f); // deep matte dark-brown recessed track

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool cornerClip = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    if (cornerClip) { cols[y * w + x] = Color.clear; continue; }

                    int edgeDist = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    bool isCornerPin = (x <= 5 || x >= w - 6) && (y <= 5 || y >= h - 6) && edgeDist >= 1 && edgeDist <= 3;
                    if (edgeDist == 0) cols[y * w + x] = outerInk;
                    else if (isCornerPin) cols[y * w + x] = (x + y) % 2 == 0 ? goldHi : goldMid;
                    else if (edgeDist == 1 || edgeDist == 2)
                    {
                        if (y >= h - 3) cols[y * w + x] = goldHi;
                        else if (y <= 2) cols[y * w + x] = goldLo;
                        else cols[y * w + x] = goldMid;
                    }
                    else if (edgeDist == 3) cols[y * w + x] = outerInk;
                    else
                    {
                        float shade = Mathf.Lerp(0.84f, 1.12f, y / (float)(h - 1));
                        cols[y * w + x] = new Color(trackDark.r * shade, trackDark.g * shade, trackDark.b * shade, trackDark.a);
                    }
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 64f, FilterMode.Point);
        }

        private static Sprite BuildSolidSoftRectSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float vy = Mathf.Abs((y / (float)(h - 1)) - 0.5f) * 2f;
                float edge = Mathf.Clamp01(1f - Mathf.Pow(vy, 4f) * 0.28f);
                for (int x = 0; x < w; x++)
                {
                    float vx = Mathf.Abs((x / (float)(w - 1)) - 0.5f) * 2f;
                    float glow = Mathf.Lerp(1.0f, 0.80f, vx * vx);
                    cols[y * w + x] = new Color(1f, 1f, 1f, edge * glow);
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), w, FilterMode.Bilinear);
        }

        private static Sprite BuildTimingDiamondCursorSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            Color ink = new Color(0.08f, 0.05f, 0.04f, 1f);
            Color gold = AntiqueGold;
            Color cream = CreamStarlight;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) / (cx - 2f);
                    float dy = Mathf.Abs(y - cy) / (cy - 2f);
                    float m = dx + dy;
                    if (m > 1.02f) { cols[y * w + x] = Color.clear; continue; }
                    if (m >= 0.80f) cols[y * w + x] = ink;
                    else if (m >= 0.45f) cols[y * w + x] = gold;
                    else cols[y * w + x] = cream;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 64f, FilterMode.Point);
        }

        // =========================================================================
        // Spawners: Dodge Trial Hazards, Motes, Catenary Chains, Purification, Cutscene #2
        // =========================================================================

        public static Map1BCircleBlastHazard SpawnCircleBlast(
            Vector3 worldPos, float radius, float telegraphDuration, int damage, float hitIFrames,
            Map1BSwordGladeAssetLibrary lib, Action onDetonate = null)
        {
            GameObject go = new GameObject("Map1B_Hazard_CircleBlast");
            go.transform.position = worldPos;
            RegisterActive(go);
            Map1BCircleBlastHazard runner = go.AddComponent<Map1BCircleBlastHazard>();
            runner.Init(radius, telegraphDuration, damage, hitIFrames, lib, onDetonate);
            return runner;
        }

        public static Map1BRootLanceHazard SpawnRootLance(
            Vector3 origin, Vector2 direction, float length, float width, float telegraphDuration,
            int damage, float hitIFrames, Map1BSwordGladeAssetLibrary lib, Action onDetonate = null)
        {
            GameObject go = new GameObject("Map1B_Hazard_RootLance");
            go.transform.position = origin;
            RegisterActive(go);
            Map1BRootLanceHazard runner = go.AddComponent<Map1BRootLanceHazard>();
            runner.Init(direction, length, width, telegraphDuration, damage, hitIFrames, lib, onDetonate);
            return runner;
        }

        public static Map1BRadialRingWaveHazard SpawnRadialRingWave(
            Vector3 origin, float maxRadius, float telegraphDuration, float expandSpeed, float ringThickness,
            int damage, float hitIFrames, Map1BSwordGladeAssetLibrary lib, Action onLaunch = null)
        {
            GameObject go = new GameObject("Map1B_Hazard_RadialRingWave");
            go.transform.position = origin;
            RegisterActive(go);
            Map1BRadialRingWaveHazard runner = go.AddComponent<Map1BRadialRingWaveHazard>();
            runner.Init(maxRadius, telegraphDuration, expandSpeed, ringThickness, damage, hitIFrames, lib, onLaunch);
            return runner;
        }

        public static Map1BVoidSweepHazard SpawnVoidSweep(
            Vector3 startPos, Vector2 travelDir, float travelLength, float laneWidth,
            float telegraphDuration, float sweepDuration, int damage, float hitIFrames,
            Map1BSwordGladeAssetLibrary lib, Action onLaunch = null)
        {
            GameObject go = new GameObject("Map1B_Hazard_VoidSweep");
            go.transform.position = startPos;
            RegisterActive(go);
            Map1BVoidSweepHazard runner = go.AddComponent<Map1BVoidSweepHazard>();
            runner.Init(travelDir, travelLength, laneWidth, telegraphDuration, sweepDuration, damage, hitIFrames, lib, onLaunch);
            return runner;
        }

        public static Map1BPurifyMotePickup SpawnPurifyMote(
            Vector3 worldPos, float lifetime, float pickupRadius,
            Map1BSwordGladeAssetLibrary lib, Action<Vector3> onCollected)
        {
            GameObject go = new GameObject("Map1B_PurifyMote");
            go.transform.position = worldPos;
            RegisterActive(go);
            Map1BPurifyMotePickup mote = go.AddComponent<Map1BPurifyMotePickup>();
            Sprite moteSp = (lib != null && lib.vfxMoteStar != null)
                ? lib.vfxMoteStar
                : ((lib != null && lib.vfxPurifyMote != null) ? lib.vfxPurifyMote : GetSparkSprite());
            mote.Init(moteSp, GetRitualRingCrispSprite(lib), lifetime, pickupRadius, lib, onCollected);
            return mote;
        }

        public static void SpawnHomingLightStream(
            Vector3 startPos, Vector3 targetSwordPos, Map1BSwordGladeAssetLibrary lib, Action onArriveAtSword)
        {
            GameObject go = new GameObject("Map1B_HomingLightStream");
            go.transform.position = startPos;
            RegisterActive(go);
            Map1BHomingLightStream runner = go.AddComponent<Map1BHomingLightStream>();
            Sprite moteSp = (lib != null && lib.vfxMoteStar != null) ? lib.vfxMoteStar : GetSparkSprite();
            runner.Init(startPos, targetSwordPos, moteSp, lib, onArriveAtSword);
        }

        public static Map1BVoidChainTether SpawnVoidChainTether(
            Vector3 monolithAnchor, Vector3 swordHiltPos, Map1BSwordGladeAssetLibrary lib)
        {
            GameObject go = new GameObject("Map1B_VoidChainTether");
            RegisterActive(go);
            Map1BVoidChainTether tether = go.AddComponent<Map1BVoidChainTether>();
            tether.Init(monolithAnchor, swordHiltPos, lib);
            return tether;
        }

        public static void SpawnPurifyClimaxWave(
            Vector3 origin, Map1BSwordGladeAssetLibrary lib, float maxRadius = 18.0f)
        {
            GameObject go = new GameObject("Map1B_VFX_PurifyShockwave");
            go.transform.position = origin;
            Map1BPurifyWaveRunner runner = go.AddComponent<Map1BPurifyWaveRunner>();
            Sprite waveSp = (lib != null && lib.vfxPurifyShockwave != null) ? lib.vfxPurifyShockwave : GetRuneRingSprite(lib);
            runner.Init(waveSp, GetRitualTargetRingSprite(lib), lib, maxRadius);
        }

        public static GameObject SpawnSocketFissureAndGeyser(Vector3 socketPos, float duration, Map1BSwordGladeAssetLibrary lib)
        {
            GameObject go = new GameObject("Map1B_VFX_SocketGeyser");
            go.transform.position = socketPos;
            Map1BSocketGeyserRunner runner = go.AddComponent<Map1BSocketGeyserRunner>();
            runner.Init(duration, lib);
            return go;
        }

        public static void SpawnMistTendrilProjectile(
            Vector3 startPos, Vector3 targetPos, float travelDuration,
            Map1BSwordGladeAssetLibrary lib, Action onArrive)
        {
            GameObject go = new GameObject("Map1B_VFX_MistTendril");
            go.transform.position = startPos;
            RegisterActive(go);
            Map1BMistTendrilRunner runner = go.AddComponent<Map1BMistTendrilRunner>();
            runner.Init(startPos, targetPos, travelDuration, lib, onArrive);
        }

        public static void SpawnVoidVortexCrack(Vector3 worldPos, float duration, Map1BSwordGladeAssetLibrary lib)
        {
            GameObject go = new GameObject("Map1B_VFX_VoidVortexCrack");
            go.transform.position = worldPos;
            RegisterActive(go);
            Map1BVoidVortexRunner runner = go.AddComponent<Map1BVoidVortexRunner>();
            runner.Init(duration, lib);
        }

        // =========================================================================
        // Textured Particle Bursts (Additive Sparks, Organic Smoke, Pixel Pebbles, Petals)
        // Strictly TwoConstants on ALL 9 VelocityOverLifetime axes!
        // =========================================================================

        public static ParticleSystem SpawnStarBurstParticles(
            Vector3 worldPos, Color colorA, Color colorB, int count,
            float speedMin, float speedMax, float lifetime, float sizeMin, float sizeMax,
            Map1BSwordGladeAssetLibrary lib, string sortingLayer = "AtmosphereFX", int sortingOrder = 22)
        {
            return SpawnTexturedBurst(worldPos, colorA, colorB, count, speedMin, speedMax, lifetime, sizeMin, sizeMax,
                GetStarParticleMaterial(lib), sortingLayer, sortingOrder, gravityMod: 0f, riseMin: 0.16f, riseMax: 0.65f);
        }

        public static ParticleSystem SpawnSoftSparkBurst(
            Vector3 worldPos, Color colorA, Color colorB, int count,
            float speedMin, float speedMax, float lifetime, float sizeMin, float sizeMax,
            Map1BSwordGladeAssetLibrary lib, string sortingLayer = "AtmosphereFX", int sortingOrder = 22)
        {
            return SpawnTexturedBurst(worldPos, colorA, colorB, count, speedMin, speedMax, lifetime, sizeMin, sizeMax,
                GetSoftSparkParticleMaterial(lib), sortingLayer, sortingOrder, gravityMod: 0f, riseMin: 0.18f, riseMax: 0.72f);
        }

        public static ParticleSystem SpawnPetalBurstParticles(
            Vector3 worldPos, Color colorA, Color colorB, int count,
            float speedMin, float speedMax, float lifetime, float sizeMin, float sizeMax,
            Map1BSwordGladeAssetLibrary lib, string sortingLayer = "AtmosphereFX", int sortingOrder = 21)
        {
            return SpawnTexturedBurst(worldPos, colorA, colorB, count, speedMin, speedMax, lifetime, sizeMin, sizeMax,
                GetPetalParticleMaterial(lib), sortingLayer, sortingOrder, gravityMod: 0.08f, riseMin: 0.30f, riseMax: 0.95f);
        }

        public static ParticleSystem SpawnMistWispBurstParticles(
            Vector3 worldPos, Color colorA, Color colorB, int count,
            float speedMin, float speedMax, float lifetime, float sizeMin, float sizeMax,
            Map1BSwordGladeAssetLibrary lib, string sortingLayer = "AtmosphereFX", int sortingOrder = 18)
        {
            return SpawnTexturedBurst(worldPos, colorA, colorB, count, speedMin, speedMax, lifetime, sizeMin, sizeMax,
                GetMistWispParticleMaterial(lib), sortingLayer, sortingOrder, gravityMod: 0f, riseMin: 0.20f, riseMax: 0.75f);
        }

        public static ParticleSystem SpawnStonePebbleBurst(
            Vector3 worldPos, int count, float speedMin, float speedMax,
            Map1BSwordGladeAssetLibrary lib, string sortingLayer = "AtmosphereFX", int sortingOrder = 19)
        {
            return SpawnTexturedBurst(
                worldPos,
                new Color(0.86f, 0.80f, 0.84f, 0.94f),
                new Color(0.55f, 0.48f, 0.58f, 0.94f),
                count, speedMin, speedMax, lifetime: 0.48f, sizeMin: 0.12f, sizeMax: 0.22f,
                GetPebbleParticleMaterial(lib), sortingLayer, sortingOrder, gravityMod: 1.45f, riseMin: 0.95f, riseMax: 2.15f);
        }

        private static ParticleSystem SpawnTexturedBurst(
            Vector3 worldPos, Color colorA, Color colorB, int count,
            float speedMin, float speedMax, float lifetime, float sizeMin, float sizeMax,
            Material particleMat, string sortingLayer, int sortingOrder,
            float gravityMod, float riseMin, float riseMax)
        {
            GameObject go = new GameObject("Map1B_TexturedParticleBurst");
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
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravityMod;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 2, 48)) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.24f;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.26f, 0.26f);
            vel.y = new ParticleSystem.MinMaxCurve(riseMin, riseMax);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(-0.32f, 0.32f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.14f), new GradientAlphaKey(0.72f, 0.56f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = sortingLayer;
                pr.sortingOrder = sortingOrder;
                pr.sharedMaterial = particleMat;
            }

            ps.Play();
            return ps;
        }

        // =========================================================================
        // Refined Procedural Helper Sprites (Feathered, Organic, Zero Harsh Blocks!)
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

        private static Sprite BuildEtchedRuneRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rOut = half - 4f;
            float rMid = rOut - 8f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float normAng = (ang + Mathf.PI) / (Mathf.PI * 2f);
                    float dOut = Mathf.Abs(d - rOut);
                    float dMid = Mathf.Abs(d - rMid);
                    float core = Mathf.Exp(-(dOut * dOut) / 3.2f);
                    float inner = Mathf.Exp(-(dMid * dMid) / 2.2f) * 0.65f;
                    float tick = 0f;
                    if (d < rOut - 1.5f && d > rMid + 1.5f)
                    {
                        float cell = normAng * 24f;
                        int idx = Mathf.FloorToInt(cell);
                        float f = cell - idx;
                        if (f > 0.30f && f < 0.70f && idx % 2 == 0) tick = 0.58f;
                    }
                    float a = Mathf.Clamp01(core + inner + tick);
                    cols[y * size + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildRadialFillSprite(int size)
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
                    float e = d / rMax;
                    float rim = Mathf.Exp(-Mathf.Pow((d - rMax) / 2.2f, 2f)) * 0.85f;
                    float interior = e < 1f ? Mathf.Lerp(0.14f, 0.42f, e * e) : 0f;
                    float a = Mathf.Clamp01(Mathf.Max(rim, interior));
                    cols[y * size + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildHollowRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rMax = half - 6f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float dist = Mathf.Abs(d - rMax);
                    float a = Mathf.Exp(-(dist * dist) / 6.5f);
                    cols[y * size + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildWindCurrentLaneSprite(int w, int h)
        {
            // Subtle dashed wind-current lane preview (delicate tapered rails + drifting wind dashes, NO MS Paint solid stripe!)
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs(y - cy) / Mathf.Max(1f, cy);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float endFade = Mathf.Clamp01(nx * 10f) * Mathf.Clamp01((1f - nx) * 10f);
                    float rail = Mathf.Exp(-Mathf.Pow((ny - 0.80f) / 0.06f, 2f)) * 0.72f;
                    bool dashOn = ((x / 12) % 2 == 0);
                    float midStream = dashOn ? Mathf.Exp(-Mathf.Pow(ny / 0.14f, 2f)) * 0.42f : 0f;
                    float sideStream = (!dashOn) ? Mathf.Exp(-Mathf.Pow((ny - 0.42f) / 0.09f, 2f)) * 0.28f : 0f;
                    float baseWash = (1f - ny * ny) * 0.16f;
                    float a = Mathf.Clamp01((rail + midStream + sideStream + baseWash) * endFade);
                    cols[y * w + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0f, 0.5f), w, FilterMode.Bilinear);
        }

        private static Sprite BuildRuneBoundaryLineSprite(int w, int h)
        {
            // Subtle dashed ground-etched rune perimeter with crisp readable dash segments & clean transparent gaps
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y - cy) / Mathf.Max(1f, cy);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float endTaper = Mathf.Clamp01(nx * 14f) * Mathf.Clamp01((1f - nx) * 14f);
                    // Crisp repeating dash pattern (10px dash, 6px gap)
                    int phase = x % 16;
                    float dashMask = phase < 10
                        ? Mathf.Clamp01(Mathf.Min(phase + 0.5f, 9.5f - phase) * 0.9f)
                        : 0f;
                    float core = Mathf.Exp(-Mathf.Pow(dy / 0.28f, 2f)) * dashMask;
                    float softEdge = Mathf.Exp(-Mathf.Pow(dy / 0.56f, 2f)) * 0.30f * dashMask;
                    // Subtle diamond tick centered in select gaps
                    float tick = (phase == 12 || phase == 13) && dy < 0.22f ? 0.35f : 0f;
                    float a = Mathf.Clamp01((core * 0.94f + softEdge + tick) * endTaper);
                    cols[y * w + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), w, FilterMode.Bilinear);
        }

        private static Sprite BuildCrackDecalSprite(int size)
        {
            // Grounded dark violet-ember scorched crack decal (organic spiderweb fissures fading softly at edges)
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
                    if (r >= 0.96f) { cols[y * size + x] = Color.clear; continue; }

                    float ang = Mathf.Atan2(dy, dx);
                    float jitter = Mathf.Sin(r * 17f + ang * 3f) * 0.16f;
                    float spokes = Mathf.Abs(Mathf.Sin((ang + jitter) * 4.5f));
                    float crack = Mathf.Clamp01((0.11f - spokes) / 0.11f) * Mathf.Clamp01(1f - r * 0.88f);
                    float scorch = Mathf.Pow(Mathf.Clamp01(1f - r / 0.82f), 1.9f) * 0.42f;
                    float core = Mathf.Clamp01((0.20f - r) / 0.20f);
                    float v = Mathf.Max(crack, core * 0.85f);
                    if (v > 0.22f)
                    {
                        Color glow = Color.Lerp(EmberCrimson, VoidAmethyst, 0.45f);
                        cols[y * size + x] = new Color(glow.r, glow.g, glow.b, Mathf.Clamp01(v * 0.92f));
                    }
                    else if (scorch > 0.03f || v > 0.05f)
                    {
                        cols[y * size + x] = new Color(VoidIndigo.r, VoidIndigo.g, VoidIndigo.b, Mathf.Clamp01(scorch + v * 0.65f));
                    }
                    else
                    {
                        cols[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size * 0.5f, FilterMode.Bilinear);
        }

        private static Sprite BuildGlyphGateSprite(int size)
        {
            // Refined antique-gold & celadon-jade sacred rune gate diamond for Nấc 3/3 (feathered luminous edges!)
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / (half - 6f);
                    float dy = Mathf.Abs(y - half) / (half - 6f);
                    float m = dx + dy;
                    Color c = Color.clear;
                    if (m <= 1.15f)
                    {
                        float outerRim = Mathf.Exp(-Mathf.Pow((m - 0.82f) / 0.09f, 2f));
                        float innerDia = Mathf.Exp(-Mathf.Pow((m - 0.48f) / 0.06f, 2f)) * 0.78f;
                        float coreStar = Mathf.Exp(-Mathf.Pow(m / 0.24f, 2f)) * 0.92f;
                        float aura = Mathf.Exp(-Mathf.Pow((m - 0.72f) / 0.26f, 2f)) * 0.32f;
                        float a = Mathf.Clamp01(outerRim + innerDia + coreStar + aura);
                        if (a > 0.01f)
                        {
                            Color col = Color.Lerp(AntiqueGold, CreamStarlight, Mathf.Clamp01(coreStar * 0.95f + outerRim * 0.35f));
                            if (innerDia > outerRim && coreStar < 0.4f)
                                col = Color.Lerp(col, CeladonJade, 0.65f);
                            c = new Color(col.r, col.g, col.b, a);
                        }
                    }
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        private static Sprite BuildTensionSegSprite(int w, int h)
        {
            // Smooth tapered jewel-capsule segment for Nấc 2/3 ornate golden-jade curved tension gauge
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs(y - cy) / Mathf.Max(1f, cy);
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - cx) / Mathf.Max(1f, cx);
                    float d = Mathf.Max(nx * 0.92f, ny * 0.98f);
                    float corner = Mathf.Sqrt(Mathf.Max(0f, nx - 0.65f) * Mathf.Max(0f, nx - 0.65f) + Mathf.Max(0f, ny - 0.45f) * Mathf.Max(0f, ny - 0.45f));
                    float mask = (d <= 0.96f && corner <= 0.42f) ? 1f : 0f;
                    float edgeSoft = Mathf.Clamp01(1f - Mathf.Max(0f, d - 0.78f) / 0.18f);
                    float hi = Mathf.Clamp01(1f - ny * 0.45f);
                    cols[y * w + x] = mask > 0.5f ? new Color(hi, hi, hi, edgeSoft) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), w, FilterMode.Bilinear);
        }

        private static Sprite BuildChainShardSprite(int size)
        {
            // Dark-iron shattered chain link piece with metallic rim for Nấc 1/3 chain-break bursts
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / 6.5f;
                    float dy = (y - half) / 4.2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;
                    if (r <= 1.05f && r >= 0.42f && dx > -0.68f) // broken C-link silhouette
                    {
                        if (r >= 0.86f || r <= 0.54f) c = new Color(0.09f, 0.06f, 0.12f, 1f);
                        else c = dy < 0f ? new Color(0.54f, 0.49f, 0.62f, 1f) : new Color(0.28f, 0.24f, 0.36f, 1f);
                    }
                    cols[y * size + x] = c;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 42f, FilterMode.Point);
        }

        private static Sprite BuildSparkSprite(int size)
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
                    float star = Mathf.Min(dx, dy) * 3.2f + Mathf.Max(dx, dy);
                    float a = star <= 1f ? Mathf.Clamp01(1.25f - star) : 0f;
                    cols[y * size + x] = a > 0.10f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 24f);
        }

        private static Sprite BuildSoftDiscSprite(int size)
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
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.95f);
                    cols[y * size + x] = a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size, FilterMode.Bilinear);
        }

        internal static float PointToSegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }
    }

    // =========================================================================
    // Wave 1: 3-Layer Ground-Etched Arcane Sigil -> Ember Smoke + Pebbles + Scorch Crack
    // =========================================================================
    public sealed class Map1BCircleBlastHazard : MonoBehaviour
    {
        private float _radius;
        private float _telegraphDur;
        private int _damage;
        private float _hitIFrames;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action _onDetonate;

        private SpriteRenderer _groundShadowSr;
        private SpriteRenderer _outerRingSr;
        private SpriteRenderer _shrinkingRingSr;
        private SpriteRenderer _crackSr;
        private SpriteRenderer _burstSr;

        private float _elapsed;
        private bool _detonated;
        private const float CrackFadeDur = 0.72f;

        public void Init(float radius, float telegraphDur, int damage, float hitIFrames, Map1BSwordGladeAssetLibrary lib, Action onDetonate)
        {
            _radius = Mathf.Max(0.80f, radius);
            _telegraphDur = Mathf.Max(0.35f, telegraphDur);
            _damage = damage;
            _hitIFrames = hitIFrames;
            _lib = lib;
            _onDetonate = onDetonate;

            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;
            Sprite ringSp = Map1BTelegraphVfx.GetRuneRingSprite(lib);
            Sprite crispSp = Map1BTelegraphVfx.GetRitualRingCrispSprite(lib);
            Sprite fillSp = Map1BTelegraphVfx.GetRadialFillSprite();
            float ringDiam = ringSp != null ? (ringSp.rect.width / Mathf.Max(1f, ringSp.pixelsPerUnit)) : 1f;
            float outerScale = (_radius * 2f) / Mathf.Max(0.05f, ringDiam);

            // Layer 1: Grounded low-opacity dark-plum/crimson etched disc in grass (NO bright flat red circle!)
            GameObject fillGo = new GameObject("EtchedGroundFill");
            fillGo.transform.SetParent(transform, false);
            _groundShadowSr = fillGo.AddComponent<SpriteRenderer>();
            _groundShadowSr.sprite = fillSp;
            _groundShadowSr.sharedMaterial = unlit;
            _groundShadowSr.sortingLayerName = "AtmosphereFX";
            _groundShadowSr.sortingOrder = 7;
            fillGo.transform.localScale = new Vector3(_radius * 2.02f, _radius * 2.02f, 1f);
            _groundShadowSr.color = new Color(0.26f, 0.06f, 0.14f, 0.28f);

            // Layer 2: Crisp dark-crimson etched outer arcane rune circle
            GameObject outerGo = new GameObject("OuterArcaneSigil");
            outerGo.transform.SetParent(transform, false);
            _outerRingSr = outerGo.AddComponent<SpriteRenderer>();
            _outerRingSr.sprite = ringSp;
            _outerRingSr.sharedMaterial = unlit;
            _outerRingSr.sortingLayerName = "AtmosphereFX";
            _outerRingSr.sortingOrder = 8;
            outerGo.transform.localScale = new Vector3(outerScale, outerScale, 1f);
            _outerRingSr.color = new Color(Map1BTelegraphVfx.EmberCrimson.r, Map1BTelegraphVfx.EmberCrimson.g, Map1BTelegraphVfx.EmberCrimson.b, 0.88f);

            // Layer 3: Delicate rotating & shrinking pale-rose additive timing ring
            GameObject shrinkGo = new GameObject("ShrinkingTimingRing");
            shrinkGo.transform.SetParent(transform, false);
            _shrinkingRingSr = shrinkGo.AddComponent<SpriteRenderer>();
            _shrinkingRingSr.sprite = crispSp;
            _shrinkingRingSr.sharedMaterial = additive;
            _shrinkingRingSr.sortingLayerName = "AtmosphereFX";
            _shrinkingRingSr.sortingOrder = 9;
            _shrinkingRingSr.color = new Color(Map1BTelegraphVfx.PaleRoseEdge.r, Map1BTelegraphVfx.PaleRoseEdge.g, Map1BTelegraphVfx.PaleRoseEdge.b, 0.72f);

            // Detonation Scorch Crack Decal
            GameObject crackGo = new GameObject("ScorchCrackDecal");
            crackGo.transform.SetParent(transform, false);
            crackGo.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            crackGo.transform.localScale = new Vector3(_radius * 1.12f, _radius * 0.94f, 1f);
            _crackSr = crackGo.AddComponent<SpriteRenderer>();
            _crackSr.sprite = Map1BTelegraphVfx.GetCrackDecalSprite();
            _crackSr.sharedMaterial = unlit;
            _crackSr.sortingLayerName = "AtmosphereFX";
            _crackSr.sortingOrder = 7;
            _crackSr.color = Color.clear;

            // Detonation Clean Shockwave Ring
            GameObject burstGo = new GameObject("DetonateRing");
            burstGo.transform.SetParent(transform, false);
            _burstSr = burstGo.AddComponent<SpriteRenderer>();
            _burstSr.sprite = Map1BTelegraphVfx.GetVoidShockwaveRingSprite(lib);
            _burstSr.sharedMaterial = additive;
            _burstSr.sortingLayerName = "AtmosphereFX";
            _burstSr.sortingOrder = 17;
            _burstSr.color = Color.clear;
        }

        private void Update()
        {
            if (UI.EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (!_detonated)
            {
                float t = Mathf.Clamp01(_elapsed / _telegraphDur);
                float fadeIn = Mathf.Clamp01(t / 0.14f);

                if (_groundShadowSr != null)
                {
                    _groundShadowSr.color = new Color(
                        Mathf.Lerp(0.18f, 0.44f, t),
                        Mathf.Lerp(0.05f, 0.08f, t),
                        Mathf.Lerp(0.16f, 0.14f, t),
                        Mathf.Lerp(0.22f, 0.38f, t) * fadeIn);
                }
                if (_outerRingSr != null)
                {
                    _outerRingSr.transform.Rotate(0f, 0f, Mathf.Lerp(26f, 92f, t) * dt);
                    Color c = Color.Lerp(Map1BTelegraphVfx.EmberCrimson, Map1BTelegraphVfx.PaleRoseEdge, t * t * 0.75f);
                    c.a = Mathf.Lerp(0.76f, 0.96f, t) * fadeIn;
                    _outerRingSr.color = c;
                }
                if (_shrinkingRingSr != null && _shrinkingRingSr.sprite != null)
                {
                    float nativeDiam = _shrinkingRingSr.sprite.rect.width / Mathf.Max(1f, _shrinkingRingSr.sprite.pixelsPerUnit);
                    float curR = Mathf.Lerp(_radius * 1.06f, _radius * 0.14f, t);
                    float sc = (curR * 2f) / Mathf.Max(0.1f, nativeDiam);
                    _shrinkingRingSr.transform.localScale = new Vector3(sc, sc, 1f);
                    _shrinkingRingSr.transform.Rotate(0f, 0f, -110f * dt);
                    _shrinkingRingSr.color = new Color(
                        Map1BTelegraphVfx.PaleRoseEdge.r,
                        Map1BTelegraphVfx.PaleRoseEdge.g,
                        Map1BTelegraphVfx.PaleRoseEdge.b,
                        Mathf.Lerp(0.45f, 0.86f, t) * fadeIn);
                }
                if (_elapsed >= _telegraphDur) Detonate();
            }
            else
            {
                float bt = Mathf.Clamp01((_elapsed - _telegraphDur) / CrackFadeDur);
                float ease = 1f - Mathf.Pow(1f - bt, 3f);
                if (_burstSr != null && _burstSr.sprite != null)
                {
                    float nativeDiam = _burstSr.sprite.rect.width / Mathf.Max(1f, _burstSr.sprite.pixelsPerUnit);
                    float sc = Mathf.Lerp(_radius * 1.15f, _radius * 2.25f, ease) / Mathf.Max(0.1f, nativeDiam);
                    _burstSr.transform.localScale = new Vector3(sc, sc, 1f);
                    _burstSr.color = new Color(Map1BTelegraphVfx.EmberCrimson.r, Map1BTelegraphVfx.EmberCrimson.g, Map1BTelegraphVfx.EmberCrimson.b, Mathf.Clamp01(1f - bt * 2.3f) * 0.58f);
                }
                if (_crackSr != null)
                {
                    float ca = bt < 0.25f ? 0.84f : Mathf.Lerp(0.84f, 0f, (bt - 0.25f) / 0.75f);
                    _crackSr.color = new Color(1f, 1f, 1f, ca);
                }
                if (_outerRingSr != null)
                {
                    Color c = _outerRingSr.color;
                    c.a = Mathf.Clamp01(1f - bt * 3.0f) * 0.65f;
                    _outerRingSr.color = c;
                }
                if (bt >= 1f) Destroy(gameObject);
            }
        }

        private void Detonate()
        {
            _detonated = true;
            if (_groundShadowSr != null) _groundShadowSr.enabled = false;
            if (_shrinkingRingSr != null) _shrinkingRingSr.enabled = false;
            if (_onDetonate != null) _onDetonate.Invoke();

            Vector3 p = transform.position + new Vector3(0f, 0.12f, 0f);
            // Upward tapered violet-ember smoke puff + crisp dirt pebbles + delicate ember sparks
            Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                p,
                new Color(0.20f, 0.08f, 0.28f, 0.52f),
                new Color(0.54f, 0.16f, 0.28f, 0.42f),
                7, 0.5f, 1.8f, 0.55f, 0.55f, 0.95f, _lib, "AtmosphereFX", 16);
            Map1BTelegraphVfx.SpawnStonePebbleBurst(p, 7, 1.1f, 2.8f, _lib);
            Map1BTelegraphVfx.SpawnSoftSparkBurst(
                p, Map1BTelegraphVfx.EmberCrimson, Map1BTelegraphVfx.PaleRoseEdge,
                11, 1.2f, 3.2f, 0.42f, 0.14f, 0.28f, _lib);

            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.08f, 0.11f);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector2 delta = (Vector2)player.transform.position - (Vector2)transform.position;
                if (delta.magnitude <= _radius * 0.90f)
                {
                    Vector2 kb = delta.sqrMagnitude > 0.01f ? delta.normalized * 4.5f : Vector2.down * 4.5f;
                    player.TakeDamageWithIFrames(_damage, kb, _hitIFrames);
                }
            }
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    // =========================================================================
    // Wave 2: Clipped Cracked-Earth Ground Fissure -> Staggered Dark Briar Root Spikes
    //         (ZERO flat PowerPoint red arrowheads!)
    // =========================================================================
    public sealed class Map1BRootLanceHazard : MonoBehaviour
    {
        private Vector2 _dir;
        private float _length;
        private float _width;
        private float _telegraphDur;
        private int _damage;
        private float _hitIFrames;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action _onDetonate;

        private SpriteRenderer _fissureSr;
        private SpriteRenderer _glowCoreSr;
        private readonly List<SpriteRenderer> _thorns = new List<SpriteRenderer>();
        private float _elapsed;
        private bool _struck;
        private const float LingerDur = 0.56f;

        public Vector2 OriginPos => transform.position;
        public Vector2 EndPos => (Vector2)transform.position + _dir * _length;

        public void Init(Vector2 dir, float length, float width, float telegraphDur, int damage, float hitIFrames, Map1BSwordGladeAssetLibrary lib, Action onDetonate)
        {
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _length = Mathf.Max(2.2f, length);
            _width = Mathf.Max(0.70f, width);
            _telegraphDur = Mathf.Max(0.35f, telegraphDur);
            _damage = damage;
            _hitIFrames = hitIFrames;
            _lib = lib;
            _onDetonate = onDetonate;

            float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;
            Sprite fissureSp = (lib != null && lib.vfxGroundFissureCrack != null)
                ? lib.vfxGroundFissureCrack
                : Map1BTelegraphVfx.GetWindLaneSprite();

            Vector3 midLocal = (Vector3)(_dir * (_length * 0.5f));

            // Layer 1 & 2: Tiled cracked-earth deep wine-crimson ground fissure strictly matching clipped segment length
            GameObject fisGo = new GameObject("GroundFissureCrack");
            fisGo.transform.SetParent(transform, false);
            fisGo.transform.localPosition = midLocal;
            fisGo.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            _fissureSr = fisGo.AddComponent<SpriteRenderer>();
            _fissureSr.sprite = fissureSp;
            _fissureSr.sharedMaterial = unlit;
            _fissureSr.drawMode = SpriteDrawMode.Tiled;
            _fissureSr.size = new Vector2(_length, _width * 0.92f);
            _fissureSr.sortingLayerName = "AtmosphereFX";
            _fissureSr.sortingOrder = 8;
            _fissureSr.color = new Color(0.96f, 0.88f, 0.90f, 0.90f);

            // Layer 3: Subtle muted wine-crimson pulse intensifying right before root eruption (NO coral additive wash!)
            GameObject glowGo = new GameObject("FissureGlowPulse");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = midLocal;
            glowGo.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            _glowCoreSr = glowGo.AddComponent<SpriteRenderer>();
            _glowCoreSr.sprite = fissureSp;
            _glowCoreSr.sharedMaterial = unlit;
            _glowCoreSr.drawMode = SpriteDrawMode.Tiled;
            _glowCoreSr.size = new Vector2(_length, _width * 0.68f);
            _glowCoreSr.sortingLayerName = "AtmosphereFX";
            _glowCoreSr.sortingOrder = 9;
            _glowCoreSr.color = new Color(Map1BTelegraphVfx.EmberCrimson.r, Map1BTelegraphVfx.EmberCrimson.g, Map1BTelegraphVfx.EmberCrimson.b, 0.14f);
        }

        private void Update()
        {
            if (UI.EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (!_struck)
            {
                float t = Mathf.Clamp01(_elapsed / _telegraphDur);
                float fadeIn = Mathf.Clamp01(t / 0.14f);
                if (_fissureSr != null)
                {
                    _fissureSr.color = new Color(0.96f, Mathf.Lerp(0.82f, 0.96f, t), Mathf.Lerp(0.84f, 0.94f, t), Mathf.Lerp(0.76f, 0.96f, t) * fadeIn);
                }
                if (_glowCoreSr != null)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(t * Mathf.PI * 6f);
                    Color fCol = Color.Lerp(Map1BTelegraphVfx.EmberCrimson, Map1BTelegraphVfx.PaleRoseEdge, t * 0.55f);
                    fCol.a = Mathf.Lerp(0.12f, 0.42f, t * t) * pulse * fadeIn;
                    _glowCoreSr.color = fCol;
                }
                if (_elapsed >= _telegraphDur) Strike();
            }
            else
            {
                float since = _elapsed - _telegraphDur;
                float lt = Mathf.Clamp01(since / LingerDur);
                for (int i = 0; i < _thorns.Count; i++)
                {
                    SpriteRenderer sr = _thorns[i];
                    if (sr == null) continue;
                    // Staggered sequential root emergence traveling down the fissure!
                    float delay = i * 0.018f;
                    float localT = Mathf.Clamp01((since - delay) / 0.085f);
                    float retract = lt > 0.64f ? Mathf.Lerp(1f, 0.22f, (lt - 0.64f) / 0.36f) : 1f;
                    float popY = Mathf.Lerp(0.06f, 0.54f, localT * localT * (3f - 2f * localT)) * retract;
                    sr.transform.localScale = new Vector3(0.50f, popY, 1f);
                    float alpha = localT > 0.01f
                        ? (lt < 0.50f ? 0.96f : Mathf.Lerp(0.96f, 0f, (lt - 0.50f) / 0.50f))
                        : 0f;
                    sr.color = new Color(1f, 1f, 1f, alpha);
                }
                if (_fissureSr != null)
                {
                    _fissureSr.color = new Color(1f, 0.85f, 0.88f, Mathf.Clamp01(1f - lt * 1.4f) * 0.62f);
                }
                if (lt >= 1f) Destroy(gameObject);
            }
        }

        private void Strike()
        {
            _struck = true;
            if (_glowCoreSr != null) _glowCoreSr.enabled = false;
            if (_onDetonate != null) _onDetonate.Invoke();

            Material mat = Map1BTelegraphVfx.UnlitMat;
            Sprite rootSp = (_lib != null && _lib.vfxVoidRootBarrier != null) ? _lib.vfxVoidRootBarrier : null;
            int count = Mathf.Clamp(Mathf.RoundToInt(_length / 1.15f), 3, 15);
            for (int i = 0; i < count; i++)
            {
                float dist = (i + 0.5f) * (_length / count);
                Vector3 lp = (Vector3)(_dir * dist) + new Vector3(0f, -0.14f, 0f);
                if (rootSp != null)
                {
                    GameObject spGo = new GameObject($"BriarSpike_{i}");
                    spGo.transform.SetParent(transform, false);
                    spGo.transform.localPosition = lp;
                    spGo.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-8f, 8f));
                    spGo.transform.localScale = new Vector3(0.50f, 0.06f, 1f);
                    SpriteRenderer sr = spGo.AddComponent<SpriteRenderer>();
                    sr.sprite = rootSp;
                    sr.sharedMaterial = mat;
                    sr.sortingLayerName = "AtmosphereFX";
                    sr.sortingOrder = 16;
                    sr.flipX = (i % 2 == 1);
                    sr.color = Color.clear;
                    _thorns.Add(sr);
                }

                // Dirt pebbles & subtle dark dust puffs popping up at spaced points along the root fissure
                if (i % 2 == 0)
                {
                    Vector3 wp = transform.position + lp + new Vector3(0f, 0.16f, 0f);
                    Map1BTelegraphVfx.SpawnStonePebbleBurst(wp, 3, 0.9f, 2.2f, _lib);
                    Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                        wp, new Color(0.18f, 0.10f, 0.24f, 0.36f), new Color(0.32f, 0.18f, 0.40f, 0.26f),
                        2, 0.3f, 1.0f, 0.42f, 0.38f, 0.65f, _lib, "AtmosphereFX", 15);
                }
            }

            Vector3 mid = transform.position + (Vector3)(_dir * (_length * 0.5f));
            Map1BTelegraphVfx.SpawnSoftSparkBurst(mid, Map1BTelegraphVfx.VoidAmethyst, Map1BTelegraphVfx.PaleRoseEdge, 10, 1.1f, 2.8f, 0.38f, 0.14f, 0.26f, _lib);
            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(_dir, 0.08f, 0.12f);

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                float d = Map1BTelegraphVfx.PointToSegmentDistance(player.transform.position, OriginPos, EndPos);
                if (d <= _width * 0.48f)
                {
                    Vector2 perp = new Vector2(-_dir.y, _dir.x);
                    Vector2 toP = (Vector2)player.transform.position - OriginPos;
                    float side = Vector2.Dot(toP, perp) >= 0f ? 1f : -1f;
                    player.TakeDamageWithIFrames(_damage, (perp * side + _dir * 0.35f).normalized * 4.8f, _hitIFrames);
                }
            }
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    // =========================================================================
    // Wave 2/3: Razor-Clean Concentric Arcane Pressure Wave (Transparent Center, Smooth Wake!)
    // =========================================================================
    public sealed class Map1BRadialRingWaveHazard : MonoBehaviour
    {
        private float _maxRadius;
        private float _telegraphDur;
        private float _expandSpeed;
        private float _ringThickness;
        private int _damage;
        private float _hitIFrames;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action _onLaunch;

        private SpriteRenderer _warnSr;
        private SpriteRenderer _waveSr;
        private SpriteRenderer _waveGlowSr;
        private float _elapsed;
        private float _curRadius;
        private bool _launched;
        private bool _hitPlayer;

        public void Init(float maxRadius, float telegraphDur, float expandSpeed, float ringThickness, int damage, float hitIFrames, Map1BSwordGladeAssetLibrary lib, Action onLaunch)
        {
            _maxRadius = Mathf.Max(6f, maxRadius);
            _telegraphDur = Mathf.Max(0.35f, telegraphDur);
            _expandSpeed = Mathf.Max(3.0f, expandSpeed);
            _ringThickness = Mathf.Clamp(ringThickness, 0.45f, 1.1f);
            _damage = damage;
            _hitIFrames = hitIFrames;
            _lib = lib;
            _onLaunch = onLaunch;

            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            GameObject warnGo = new GameObject("RingWaveWarn");
            warnGo.transform.SetParent(transform, false);
            _warnSr = warnGo.AddComponent<SpriteRenderer>();
            _warnSr.sprite = Map1BTelegraphVfx.GetRitualRingCrispSprite(lib);
            _warnSr.sharedMaterial = unlit;
            _warnSr.sortingLayerName = "AtmosphereFX";
            _warnSr.sortingOrder = 10;
            _warnSr.color = new Color(Map1BTelegraphVfx.EmberCrimson.r, Map1BTelegraphVfx.EmberCrimson.g, Map1BTelegraphVfx.EmberCrimson.b, 0.72f); // #7A1E36 muted wine-crimson

            // Alpha-blended deep wine-crimson inner aura (#7A1E36) / #D9586E leading rim pressure wave
            GameObject waveGo = new GameObject("RingWavePressureBase");
            waveGo.transform.SetParent(transform, false);
            _waveSr = waveGo.AddComponent<SpriteRenderer>();
            _waveSr.sprite = Map1BTelegraphVfx.GetVoidShockwaveRingSprite(lib);
            _waveSr.sharedMaterial = unlit;
            _waveSr.sortingLayerName = "AtmosphereFX";
            _waveSr.sortingOrder = 16;
            _waveSr.color = Color.clear;

            // Subtle deep crimson-ember leading-rim sheen (zero wide hot-pink halo!)
            GameObject glowGo = new GameObject("RingWaveLeadGlow");
            glowGo.transform.SetParent(transform, false);
            _waveGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _waveGlowSr.sprite = Map1BTelegraphVfx.GetVoidShockwaveRingSprite(lib);
            _waveGlowSr.sharedMaterial = additive;
            _waveGlowSr.sortingLayerName = "AtmosphereFX";
            _waveGlowSr.sortingOrder = 17;
            _waveGlowSr.color = Color.clear;
        }

        private void Update()
        {
            if (UI.EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (!_launched)
            {
                float t = Mathf.Clamp01(_elapsed / _telegraphDur);
                if (_warnSr != null && _warnSr.sprite != null)
                {
                    float nativeDiam = _warnSr.sprite.rect.width / Mathf.Max(1f, _warnSr.sprite.pixelsPerUnit);
                    float sc = Mathf.Lerp(2.8f, 0.95f, t) / Mathf.Max(0.1f, nativeDiam);
                    _warnSr.transform.localScale = new Vector3(sc, sc, 1f);
                    _warnSr.transform.Rotate(0f, 0f, 110f * dt);
                    _warnSr.color = new Color(Map1BTelegraphVfx.PaleRoseEdge.r, Map1BTelegraphVfx.PaleRoseEdge.g, Map1BTelegraphVfx.PaleRoseEdge.b, Mathf.Lerp(0.32f, 0.74f, t));
                }
                if (_elapsed >= _telegraphDur)
                {
                    _launched = true;
                    _curRadius = 0.85f;
                    if (_warnSr != null) _warnSr.enabled = false;
                    if (_onLaunch != null) _onLaunch.Invoke();
                    Map1BTelegraphVfx.SpawnSoftSparkBurst(
                        transform.position + new Vector3(0f, 0.18f, 0f),
                        Map1BTelegraphVfx.EmberCrimson, Map1BTelegraphVfx.VoidAmethyst,
                        12, 1.8f, 4.0f, 0.38f, 0.14f, 0.28f, _lib);
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.08f, 0.14f);
                }
                return;
            }

            _curRadius += _expandSpeed * dt;
            float progress = Mathf.Clamp01(_curRadius / _maxRadius);
            float env = progress < 0.06f
                ? (progress / 0.06f)
                : (progress > 0.80f ? Mathf.Lerp(1f, 0f, (progress - 0.80f) / 0.20f) : 1f);

            if (_waveSr != null && _waveSr.sprite != null)
            {
                float nativeDiam = _waveSr.sprite.rect.width / Mathf.Max(1f, _waveSr.sprite.pixelsPerUnit);
                float sc = (_curRadius * 2f) / Mathf.Max(0.1f, nativeDiam);
                _waveSr.transform.localScale = new Vector3(sc, sc, 1f);
                _waveSr.color = new Color(1f, 1f, 1f, env * 0.90f);
                if (_waveGlowSr != null)
                {
                    _waveGlowSr.transform.localScale = new Vector3(sc * 1.003f, sc * 1.003f, 1f);
                    _waveGlowSr.color = new Color(Map1BTelegraphVfx.EmberCrimson.r, Map1BTelegraphVfx.EmberCrimson.g, Map1BTelegraphVfx.EmberCrimson.b, env * 0.14f);
                }
            }

            if (!_hitPlayer)
            {
                ArenPlayerController player = ArenPlayerController.Instance;
                if (player != null && !player.IsDead && !player.IsRolling)
                {
                    Vector2 delta = (Vector2)player.transform.position - (Vector2)transform.position;
                    float dist = delta.magnitude;
                    if (Mathf.Abs(dist - _curRadius) <= _ringThickness * 0.48f)
                    {
                        _hitPlayer = true;
                        Vector2 pushDir = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.left;
                        player.TakeDamageWithIFrames(_damage, pushDir * 5.2f, _hitIFrames);
                    }
                }
            }

            if (_curRadius >= _maxRadius) Destroy(gameObject);
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    // =========================================================================
    // Wave 3: Subtle Dashed Wind-Current Preview -> Multi-Layered Tapered Crescent Slash
    // =========================================================================
    public sealed class Map1BVoidSweepHazard : MonoBehaviour
    {
        private Vector2 _dir;
        private float _length;
        private float _laneWidth;
        private float _telegraphDur;
        private float _sweepDur;
        private int _damage;
        private float _hitIFrames;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action _onLaunch;

        private SpriteRenderer _laneSr;
        private SpriteRenderer _slashBaseSr;
        private SpriteRenderer _slashGlowSr;
        private float _elapsed;
        private float _swirlTimer;
        private bool _launched;
        private bool _hitPlayer;

        public void Init(Vector2 travelDir, float length, float laneWidth, float telegraphDur, float sweepDur, int damage, float hitIFrames, Map1BSwordGladeAssetLibrary lib, Action onLaunch)
        {
            _dir = travelDir.sqrMagnitude > 0.001f ? travelDir.normalized : Vector2.left;
            _length = Mathf.Max(3.5f, length);
            _laneWidth = Mathf.Max(1.0f, laneWidth);
            _telegraphDur = Mathf.Max(0.35f, telegraphDur);
            _sweepDur = Mathf.Max(0.32f, sweepDur);
            _damage = damage;
            _hitIFrames = hitIFrames;
            _lib = lib;
            _onLaunch = onLaunch;

            float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            // Layer 1: Subtle dashed wind-current lane preview (no harsh neon stripe or giant triangle!)
            GameObject laneGo = new GameObject("WindCurrentLanePreview");
            laneGo.transform.SetParent(transform, false);
            laneGo.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            laneGo.transform.localScale = new Vector3(_length, _laneWidth * 1.35f, 1f);
            _laneSr = laneGo.AddComponent<SpriteRenderer>();
            _laneSr.sprite = Map1BTelegraphVfx.GetWindLaneSprite();
            _laneSr.sharedMaterial = unlit;
            _laneSr.sortingLayerName = "AtmosphereFX";
            _laneSr.sortingOrder = 8;
            _laneSr.color = new Color(Map1BTelegraphVfx.EmberCrimson.r, Map1BTelegraphVfx.EmberCrimson.g, Map1BTelegraphVfx.EmberCrimson.b, 0.42f);

            Sprite slashSp = (lib != null && lib.vfxTaperedSlashCrescent != null)
                ? lib.vfxTaperedSlashCrescent
                : Map1BTelegraphVfx.GetHollowRingSprite();
            float nativeW = slashSp != null ? (slashSp.rect.width / Mathf.Max(1f, slashSp.pixelsPerUnit)) : 2f;
            float sc = (_laneWidth * 1.32f) / Mathf.Max(0.1f, nativeW);

            // Layer 2: Multi-layered tapered wind-blade crescent (indigo wake + pale silver-lavender leading edge)
            GameObject slashGo = new GameObject("SweepWindBladeBase");
            slashGo.transform.SetParent(transform, false);
            slashGo.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            slashGo.transform.localScale = new Vector3(sc * 0.85f, sc, 1f);
            _slashBaseSr = slashGo.AddComponent<SpriteRenderer>();
            _slashBaseSr.sprite = slashSp;
            _slashBaseSr.sharedMaterial = unlit;
            _slashBaseSr.sortingLayerName = "AtmosphereFX";
            _slashBaseSr.sortingOrder = 18;
            _slashBaseSr.color = Color.clear;

            // Layer 3: Soft additive silver-lavender razor edge sheen
            GameObject glowGo = new GameObject("SweepWindBladeGlow");
            glowGo.transform.SetParent(slashGo.transform, false);
            glowGo.transform.localScale = new Vector3(1.06f, 1.04f, 1f);
            _slashGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _slashGlowSr.sprite = slashSp;
            _slashGlowSr.sharedMaterial = additive;
            _slashGlowSr.sortingLayerName = "AtmosphereFX";
            _slashGlowSr.sortingOrder = 19;
            _slashGlowSr.color = Color.clear;
        }

        private void Update()
        {
            if (UI.EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (!_launched)
            {
                float t = Mathf.Clamp01(_elapsed / _telegraphDur);
                if (_laneSr != null)
                {
                    float pulse = 0.82f + 0.18f * Mathf.Sin(t * Mathf.PI * 6f);
                    Color c = Color.Lerp(Map1BTelegraphVfx.EmberCrimson, Map1BTelegraphVfx.PaleRoseEdge, t * 0.55f);
                    c.a = Mathf.Lerp(0.30f, 0.58f, t) * pulse;
                    _laneSr.color = c;
                }
                if (_elapsed >= _telegraphDur)
                {
                    _launched = true;
                    if (_onLaunch != null) _onLaunch.Invoke();
                    if (CombatFeelManager.Instance != null)
                        CombatFeelManager.Instance.TriggerCameraShake(_dir, 0.07f, 0.12f);
                }
            }
            else
            {
                float st = Mathf.Clamp01((_elapsed - _telegraphDur) / _sweepDur);
                Vector3 curPos = transform.position + (Vector3)(_dir * (_length * st));
                float a = st < 0.12f ? (st / 0.12f) : (st > 0.80f ? (1f - st) / 0.20f : 1f);
                a = Mathf.Clamp01(a);

                if (_slashBaseSr != null)
                {
                    _slashBaseSr.transform.position = curPos + new Vector3(0f, 0.22f, 0f);
                    _slashBaseSr.color = new Color(1f, 1f, 1f, a * 0.92f);
                }
                if (_slashGlowSr != null)
                {
                    _slashGlowSr.color = new Color(0.90f, 0.84f, 1.0f, a * 0.52f);
                }
                if (_laneSr != null)
                {
                    Color c = _laneSr.color;
                    c.a = Mathf.Clamp01((1f - st * 1.6f) * 0.36f);
                    _laneSr.color = c;
                }

                // Swirling translucent wind-streak puffs & tiny lavender glints behind the crescent
                _swirlTimer -= dt;
                if (_swirlTimer <= 0f && st < 0.88f)
                {
                    _swirlTimer = 0.065f;
                    Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                        curPos + new Vector3(0f, 0.18f, 0f),
                        new Color(0.24f, 0.12f, 0.38f, 0.32f), new Color(0.56f, 0.36f, 0.78f, 0.24f),
                        2, 0.25f, 0.9f, 0.36f, 0.42f, 0.72f, _lib, "AtmosphereFX", 16);
                    Map1BTelegraphVfx.SpawnSoftSparkBurst(
                        curPos + new Vector3(0f, 0.22f, 0f),
                        new Color(0.92f, 0.86f, 1.0f, 0.82f), Map1BTelegraphVfx.PaleRoseEdge,
                        2, 0.4f, 1.2f, 0.28f, 0.12f, 0.20f, _lib);
                }

                if (!_hitPlayer)
                {
                    ArenPlayerController player = ArenPlayerController.Instance;
                    if (player != null && !player.IsDead)
                    {
                        Vector2 rel = (Vector2)player.transform.position - (Vector2)curPos;
                        float along = Mathf.Abs(Vector2.Dot(rel, _dir));
                        Vector2 perp = new Vector2(-_dir.y, _dir.x);
                        float across = Mathf.Abs(Vector2.Dot(rel, perp));
                        if (along <= 0.76f && across <= _laneWidth * 0.48f)
                        {
                            _hitPlayer = true;
                            player.TakeDamageWithIFrames(_damage, _dir * 5.2f, _hitIFrames);
                        }
                    }
                }
                if (st >= 1f) Destroy(gameObject);
            }
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    // =========================================================================
    // Purifying Light Mote (Warm Cream-Jade Glow + Micro-Sparkles -> Graceful Bezier Ribbon)
    // =========================================================================
    public sealed class Map1BPurifyMotePickup : MonoBehaviour
    {
        private float _lifetime;
        private float _pickupRadius;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action<Vector3> _onCollected;
        private SpriteRenderer _orbSr;
        private SpriteRenderer _auraSr;
        private SpriteRenderer _ringSr;
        private float _elapsed;
        private float _phase;
        private float _microSparkTimer;
        private bool _collected;

        public void Init(Sprite orbSprite, Sprite ringSprite, float lifetime, float pickupRadius, Map1BSwordGladeAssetLibrary lib, Action<Vector3> onCollected)
        {
            _lifetime = Mathf.Max(3f, lifetime);
            _pickupRadius = Mathf.Max(0.60f, pickupRadius);
            _lib = lib;
            _onCollected = onCollected;
            _phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            // Layer 1: Delicate etched celadon-gold ground filigree halo
            GameObject ringGo = new GameObject("MoteGroundRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            _ringSr = ringGo.AddComponent<SpriteRenderer>();
            _ringSr.sprite = ringSprite;
            _ringSr.sharedMaterial = additive;
            _ringSr.sortingLayerName = "AtmosphereFX";
            _ringSr.sortingOrder = 15;
            _ringSr.color = new Color(Map1BTelegraphVfx.CeladonJade.r, Map1BTelegraphVfx.CeladonJade.g, Map1BTelegraphVfx.CeladonJade.b, 0.58f);

            // Layer 3: Soft warm cream-jade additive outer aura
            GameObject auraGo = new GameObject("MoteSoftAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            _auraSr = auraGo.AddComponent<SpriteRenderer>();
            _auraSr.sprite = (lib != null && lib.vfxSanctuaryRadialGlow != null)
                ? lib.vfxSanctuaryRadialGlow
                : Map1BTelegraphVfx.GetSoftDiscSprite();
            _auraSr.sharedMaterial = additive;
            _auraSr.sortingLayerName = "AtmosphereFX";
            _auraSr.sortingOrder = 16;
            _auraSr.color = new Color(Map1BTelegraphVfx.CreamStarlight.r, Map1BTelegraphVfx.CreamStarlight.g, Map1BTelegraphVfx.CreamStarlight.b, 0.42f);

            // Layer 2: Crisp 4-point pixel starlight diamond icon
            GameObject orbGo = new GameObject("MoteStarOrb");
            orbGo.transform.SetParent(transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            _orbSr = orbGo.AddComponent<SpriteRenderer>();
            _orbSr.sprite = orbSprite;
            _orbSr.sharedMaterial = unlit;
            _orbSr.sortingLayerName = "AtmosphereFX";
            _orbSr.sortingOrder = 17;
            _orbSr.color = Color.white;
        }

        private void Update()
        {
            if (_collected || UI.EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;
            _elapsed += dt;

            float fadeIn = Mathf.Clamp01(_elapsed / 0.25f);
            float fadeOut = _elapsed > (_lifetime - 0.60f) ? Mathf.Clamp01((_lifetime - _elapsed) / 0.60f) : 1f;
            float alpha = fadeIn * fadeOut;
            float bob = Mathf.Sin(_elapsed * 3.8f + _phase) * 0.11f;

            if (_orbSr != null)
            {
                float sc = (0.70f + 0.08f * Mathf.Sin(_elapsed * 5.6f + _phase)) * Mathf.Lerp(0.40f, 1.0f, fadeIn);
                _orbSr.transform.localPosition = new Vector3(0f, 0.38f + bob, 0f);
                _orbSr.transform.localScale = new Vector3(sc, sc, 1f);
                _orbSr.transform.Rotate(0f, 0f, 36f * dt);
                _orbSr.color = new Color(1f, 1f, 1f, alpha);
            }
            if (_auraSr != null)
            {
                float asc = 0.38f + 0.06f * Mathf.Sin(_elapsed * 4.2f + _phase);
                _auraSr.transform.localPosition = new Vector3(0f, 0.38f + bob, 0f);
                _auraSr.transform.localScale = new Vector3(asc, asc, 1f);
                _auraSr.color = new Color(1f, 0.98f, 0.90f, 0.44f * alpha);
            }
            if (_ringSr != null && _ringSr.sprite != null)
            {
                float nativeDiam = _ringSr.sprite.rect.width / Mathf.Max(1f, _ringSr.sprite.pixelsPerUnit);
                float worldDiam = 0.86f + 0.14f * Mathf.Sin(_elapsed * 3.6f + _phase);
                float hs = worldDiam / Mathf.Max(0.1f, nativeDiam);
                _ringSr.transform.localScale = new Vector3(hs, hs * 0.72f, 1f);
                _ringSr.transform.Rotate(0f, 0f, -24f * dt);
                _ringSr.color = new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, 0.62f * alpha);
            }

            _microSparkTimer -= dt;
            if (_microSparkTimer <= 0f && alpha > 0.4f)
            {
                _microSparkTimer = 0.55f;
                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    transform.position + new Vector3(0f, 0.36f + bob, 0f),
                    Map1BTelegraphVfx.CreamStarlight, Map1BTelegraphVfx.CeladonJade,
                    2, 0.18f, 0.55f, 0.45f, 0.10f, 0.18f, _lib);
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead && Vector2.Distance(player.transform.position, transform.position) <= _pickupRadius)
            {
                _collected = true;
                Vector3 pickupPos = transform.position;
                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    pickupPos + new Vector3(0f, 0.30f, 0f),
                    Map1BTelegraphVfx.CreamStarlight, Map1BTelegraphVfx.CeladonJade,
                    10, 1.0f, 2.5f, 0.42f, 0.14f, 0.28f, _lib);
                if (_onCollected != null) _onCollected.Invoke(pickupPos);
                Destroy(gameObject);
                return;
            }
            if (_elapsed >= _lifetime) Destroy(gameObject);
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    public sealed class Map1BHomingLightStream : MonoBehaviour
    {
        private Vector3 _p0;
        private Vector3 _p1;
        private Vector3 _p2;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action _onArrive;
        private LineRenderer _trailLr;
        private readonly Vector3[] _trailPts = new Vector3[12];
        private float _elapsed;
        private float _trailTimer;
        private const float TravelDuration = 0.52f;

        public void Init(Vector3 start, Vector3 target, Sprite orbSprite, Map1BSwordGladeAssetLibrary lib, Action onArrive)
        {
            _p0 = start + new Vector3(0f, 0.35f, 0f);
            _p2 = target;
            _lib = lib;
            Vector3 mid = (_p0 + _p2) * 0.5f;
            Vector2 perp = Vector2.Perpendicular(((Vector2)(_p2 - _p0)).normalized);
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _p1 = mid + (Vector3)(perp * (side * 1.55f)) + new Vector3(0f, 1.05f, 0f);
            _onArrive = onArrive;

            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = orbSprite;
            sr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            sr.sortingLayerName = "AtmosphereFX";
            sr.sortingOrder = 21;
            sr.color = Map1BTelegraphVfx.CreamStarlight;
            transform.localScale = new Vector3(0.76f, 0.76f, 1f);

            // Graceful fading additive cream-jade Bezier wisp ribbon
            _trailLr = gameObject.AddComponent<LineRenderer>();
            _trailLr.useWorldSpace = true;
            _trailLr.positionCount = _trailPts.Length;
            _trailLr.startWidth = 0.16f;
            _trailLr.endWidth = 0.01f;
            _trailLr.numCapVertices = 3;
            _trailLr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            _trailLr.sortingLayerName = "AtmosphereFX";
            _trailLr.sortingOrder = 20;
            _trailLr.startColor = new Color(Map1BTelegraphVfx.CreamStarlight.r, Map1BTelegraphVfx.CreamStarlight.g, Map1BTelegraphVfx.CreamStarlight.b, 0.76f);
            _trailLr.endColor = new Color(Map1BTelegraphVfx.CeladonJade.r, Map1BTelegraphVfx.CeladonJade.g, Map1BTelegraphVfx.CeladonJade.b, 0.0f);
            for (int i = 0; i < _trailPts.Length; i++) _trailPts[i] = _p0;
            _trailLr.SetPositions(_trailPts);
        }

        private Vector3 SampleBezier(float t)
        {
            float e = t * t * (3f - 2f * t);
            Vector3 a = Vector3.Lerp(_p0, _p1, e);
            Vector3 b = Vector3.Lerp(_p1, _p2, e);
            return Vector3.Lerp(a, b, e);
        }

        private void Update()
        {
            if (UI.EscMenuHud.IsMenuOpen) return;
            float dt = Time.deltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / TravelDuration);
            transform.position = SampleBezier(t);
            transform.Rotate(0f, 0f, 240f * dt);

            if (_trailLr != null)
            {
                for (int i = 0; i < _trailPts.Length; i++)
                {
                    float sampleT = Mathf.Clamp01(t - i * 0.035f);
                    _trailPts[i] = SampleBezier(sampleT);
                }
                _trailLr.SetPositions(_trailPts);
            }

            _trailTimer -= dt;
            if (_trailTimer <= 0f)
            {
                _trailTimer = 0.055f;
                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    transform.position, Map1BTelegraphVfx.CreamStarlight, Map1BTelegraphVfx.CeladonJade,
                    2, 0.15f, 0.65f, 0.28f, 0.10f, 0.20f, _lib);
            }
            if (t >= 1f)
            {
                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    _p2, Map1BTelegraphVfx.AntiqueGold, Map1BTelegraphVfx.CeladonJade,
                    12, 1.0f, 2.6f, 0.44f, 0.14f, 0.28f, _lib);
                if (_onArrive != null) _onArrive.Invoke();
                Destroy(gameObject);
            }
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    // =========================================================================
    // Nấc 1/3: Sagging Catenary Dark-Iron & Amethyst Arcane Chain Shattering into Link Shards!
    // =========================================================================
    public sealed class Map1BVoidChainTether : MonoBehaviour
    {
        private Vector3 _anchorA;
        private Vector3 _anchorB;
        private Map1BSwordGladeAssetLibrary _lib;
        private LineRenderer _line;
        private LineRenderer _glowLine;
        private SpriteRenderer _anchorGlowSr;
        private readonly Vector3[] _pts = new Vector3[12];
        private float _redShakeTimer;
        private float _tensionVibration;
        private float _animTime;

        public void Init(Vector3 monolithAnchor, Vector3 swordHiltPos, Map1BSwordGladeAssetLibrary lib)
        {
            _anchorA = monolithAnchor;
            _anchorB = swordHiltPos;
            _lib = lib;

            // Layer 2: Hammered dark-iron & amethyst tiled chain curve with natural gravity catenary sag
            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.positionCount = _pts.Length;
            _line.startWidth = 0.21f;
            _line.endWidth = 0.18f;
            _line.textureMode = LineTextureMode.Tile;
            _line.textureScale = new Vector2(1.25f, 1f);
            _line.sharedMaterial = Map1BTelegraphVfx.GetChainLineMaterial(lib);
            _line.sortingLayerName = "AtmosphereFX";
            _line.sortingOrder = 18;
            _line.startColor = Color.white;
            _line.endColor = Color.white;

            // Layer 3: Subtle additive amethyst energy thread running along the chain links
            GameObject glowGo = new GameObject("ChainAmethystAura");
            glowGo.transform.SetParent(transform, false);
            _glowLine = glowGo.AddComponent<LineRenderer>();
            _glowLine.useWorldSpace = true;
            _glowLine.positionCount = _pts.Length;
            _glowLine.startWidth = 0.12f;
            _glowLine.endWidth = 0.10f;
            _glowLine.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            _glowLine.sortingLayerName = "AtmosphereFX";
            _glowLine.sortingOrder = 19;
            _glowLine.startColor = new Color(Map1BTelegraphVfx.VoidAmethyst.r, Map1BTelegraphVfx.VoidAmethyst.g, Map1BTelegraphVfx.VoidAmethyst.b, 0.36f);
            _glowLine.endColor = new Color(Map1BTelegraphVfx.VoidAmethyst.r, Map1BTelegraphVfx.VoidAmethyst.g, Map1BTelegraphVfx.VoidAmethyst.b, 0.36f);

            // Delicate monolith anchor rune flare
            GameObject ancGo = new GameObject("ChainMonolithNode");
            ancGo.transform.SetParent(transform, false);
            ancGo.transform.position = _anchorA;
            ancGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            _anchorGlowSr = ancGo.AddComponent<SpriteRenderer>();
            _anchorGlowSr.sprite = (lib != null && lib.vfxSoftSparkDiamond != null) ? lib.vfxSoftSparkDiamond : Map1BTelegraphVfx.GetSparkSprite();
            _anchorGlowSr.sharedMaterial = Map1BTelegraphVfx.SoftAdditiveMat;
            _anchorGlowSr.sortingLayerName = "AtmosphereFX";
            _anchorGlowSr.sortingOrder = 20;
            _anchorGlowSr.color = new Color(0.76f, 0.50f, 0.96f, 0.72f);

            UpdateLinePositions(0f);
        }

        public void SetTensionLevel(float normalized01)
        {
            _tensionVibration = Mathf.Clamp01(normalized01);
        }

        public void TriggerMissFlash()
        {
            _redShakeTimer = 0.36f;
        }

        public void ShatterAndDestroy()
        {
            Sprite shardSp = Map1BTelegraphVfx.GetChainShardSprite();
            for (int i = 0; i < 6; i++)
            {
                float t = (i + 0.5f) / 6f;
                Vector3 pt = SampleCatenary(t, 0f);

                // Spawn physically falling dark-iron chain link shards!
                GameObject shGo = new GameObject($"ChainShard_{i}");
                shGo.transform.position = pt;
                Map1BFallingChainShardRunner shard = shGo.AddComponent<Map1BFallingChainShardRunner>();
                shard.Init(shardSp);

                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    pt, Map1BTelegraphVfx.AntiqueGold, Map1BTelegraphVfx.VoidAmethyst,
                    6, 1.2f, 3.2f, 0.46f, 0.14f, 0.28f, _lib);
            }
            Destroy(gameObject);
        }

        private Vector3 SampleCatenary(float t, float shakeAmp)
        {
            Vector3 p = Vector3.Lerp(_anchorA, _anchorB, t);
            float sag = Mathf.Sin(t * Mathf.PI);
            // Natural slight downward catenary sag (-0.26u) tightening as tension peaks
            float catenaryDrop = -0.26f * (1f - _tensionVibration * 0.48f) * sag;
            Vector2 dir = ((Vector2)(_anchorB - _anchorA)).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float vib = shakeAmp > 0f
                ? Mathf.Sin(_animTime * 72f + t * 14f) * shakeAmp * sag
                : Mathf.Sin(_animTime * (12f + _tensionVibration * 36f) + t * 9f) * (0.012f + _tensionVibration * 0.042f) * sag;
            return p + new Vector3(0f, catenaryDrop, 0f) + (Vector3)(perp * vib);
        }

        private void UpdateLinePositions(float shakeAmp)
        {
            if (_line == null) return;
            for (int i = 0; i < _pts.Length; i++)
            {
                float t = i / (float)(_pts.Length - 1);
                _pts[i] = SampleCatenary(t, shakeAmp);
            }
            _line.SetPositions(_pts);
            if (_glowLine != null) _glowLine.SetPositions(_pts);
        }

        private void Update()
        {
            _animTime += Time.unscaledDeltaTime;
            if (_redShakeTimer > 0f)
            {
                _redShakeTimer -= Time.unscaledDeltaTime;
                UpdateLinePositions(0.13f);
                Color red = new Color(Map1BTelegraphVfx.PaleRoseEdge.r, Map1BTelegraphVfx.PaleRoseEdge.g, Map1BTelegraphVfx.PaleRoseEdge.b, 0.95f);
                if (_line != null) { _line.startColor = red; _line.endColor = red; }
                if (_glowLine != null) { _glowLine.startColor = red; _glowLine.endColor = red; }
                if (_anchorGlowSr != null) _anchorGlowSr.color = red;
            }
            else
            {
                UpdateLinePositions(0f);
                if (_line != null) { _line.startColor = Color.white; _line.endColor = Color.white; }
                float glowA = Mathf.Lerp(0.28f, 0.68f, _tensionVibration) * (0.86f + 0.14f * Mathf.Sin(_animTime * 7f));
                Color gCol = Color.Lerp(Map1BTelegraphVfx.VoidAmethyst, Map1BTelegraphVfx.AntiqueGold, _tensionVibration * 0.55f);
                gCol.a = glowA;
                if (_glowLine != null) { _glowLine.startColor = gCol; _glowLine.endColor = gCol; }
                if (_anchorGlowSr != null)
                {
                    _anchorGlowSr.transform.Rotate(0f, 0f, 75f * Time.unscaledDeltaTime);
                    _anchorGlowSr.color = new Color(gCol.r, gCol.g, gCol.b, Mathf.Clamp01(glowA + 0.25f));
                }
            }
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    internal sealed class Map1BFallingChainShardRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Vector2 _vel;
        private float _rotSpeed;
        private float _elapsed;
        private const float Lifetime = 0.56f;

        public void Init(Sprite shardSp)
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = shardSp;
            _sr.sharedMaterial = Map1BTelegraphVfx.UnlitMat;
            _sr.sortingLayerName = "AtmosphereFX";
            _sr.sortingOrder = 21;
            _vel = new Vector2(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(1.4f, 3.0f));
            _rotSpeed = UnityEngine.Random.Range(-420f, 420f);
            float sc = UnityEngine.Random.Range(0.75f, 1.15f);
            transform.localScale = new Vector3(sc, sc, 1f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            _vel.y -= 9.5f * dt;
            transform.position += new Vector3(_vel.x * dt, _vel.y * dt, 0f);
            transform.Rotate(0f, 0f, _rotSpeed * dt);

            float t = Mathf.Clamp01(_elapsed / Lifetime);
            if (_sr != null)
                _sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Max(0f, (t - 0.45f) / 0.55f)));
            if (t >= 1f) Destroy(gameObject);
        }
    }

    // =========================================================================
    // Phase 4 Climax: Feathered Cream-Gold & Celadon Purification Mandala Wave
    // =========================================================================
    public sealed class Map1BPurifyWaveRunner : MonoBehaviour
    {
        private SpriteRenderer _waveSr;
        private SpriteRenderer _innerGoldSr;
        private float _maxRadius;
        private float _elapsed;
        private const float Duration = 1.35f;

        public void Init(Sprite waveSp, Sprite ringSp, Map1BSwordGladeAssetLibrary lib, float maxRadius)
        {
            _maxRadius = Mathf.Max(8f, maxRadius);
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            GameObject waveGo = new GameObject("PurifyWaveOuter");
            waveGo.transform.SetParent(transform, false);
            _waveSr = waveGo.AddComponent<SpriteRenderer>();
            _waveSr.sprite = waveSp;
            _waveSr.sharedMaterial = additive;
            _waveSr.sortingLayerName = "AtmosphereFX";
            _waveSr.sortingOrder = 22;
            _waveSr.color = Map1BTelegraphVfx.CeladonJade;

            GameObject innerGo = new GameObject("PurifyWaveGold");
            innerGo.transform.SetParent(transform, false);
            _innerGoldSr = innerGo.AddComponent<SpriteRenderer>();
            _innerGoldSr.sprite = ringSp;
            _innerGoldSr.sharedMaterial = additive;
            _innerGoldSr.sortingLayerName = "AtmosphereFX";
            _innerGoldSr.sortingOrder = 23;
            _innerGoldSr.color = Map1BTelegraphVfx.AntiqueGold;

            Map1BTelegraphVfx.SpawnSoftSparkBurst(
                transform.position + new Vector3(0f, 0.45f, 0f),
                Map1BTelegraphVfx.CreamStarlight, Map1BTelegraphVfx.CeladonJade,
                28, 2.2f, 5.8f, 1.05f, 0.16f, 0.34f, lib);
            Map1BTelegraphVfx.SpawnPetalBurstParticles(
                transform.position + new Vector3(0f, 0.50f, 0f),
                new Color(0.84f, 0.98f, 0.88f, 0.92f), Map1BTelegraphVfx.AntiqueGold,
                26, 1.6f, 4.8f, 1.45f, 0.20f, 0.36f, lib);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / Duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            if (_waveSr != null && _waveSr.sprite != null)
            {
                float nativeDiam = _waveSr.sprite.rect.width / Mathf.Max(1f, _waveSr.sprite.pixelsPerUnit);
                float scale = Mathf.Lerp(0.8f, (_maxRadius * 2f) / Mathf.Max(0.1f, nativeDiam), ease);
                _waveSr.transform.localScale = new Vector3(scale, scale * 0.78f, 1f);
                _waveSr.transform.Rotate(0f, 0f, 16f * dt);
                float a = t < 0.16f ? Mathf.Lerp(0.45f, 0.82f, t / 0.16f) : Mathf.Lerp(0.82f, 0f, (t - 0.16f) / 0.84f);
                _waveSr.color = new Color(Map1BTelegraphVfx.CeladonJade.r, Map1BTelegraphVfx.CeladonJade.g, Map1BTelegraphVfx.CeladonJade.b, a);
            }
            if (_innerGoldSr != null && _innerGoldSr.sprite != null)
            {
                float nativeDiam = _innerGoldSr.sprite.rect.width / Mathf.Max(1f, _innerGoldSr.sprite.pixelsPerUnit);
                float scale = Mathf.Lerp(0.5f, (_maxRadius * 1.45f) / Mathf.Max(0.1f, nativeDiam), ease);
                _innerGoldSr.transform.localScale = new Vector3(scale, scale * 0.78f, 1f);
                _innerGoldSr.transform.Rotate(0f, 0f, -38f * dt);
                _innerGoldSr.color = new Color(Map1BTelegraphVfx.AntiqueGold.r, Map1BTelegraphVfx.AntiqueGold.g, Map1BTelegraphVfx.AntiqueGold.b, Mathf.Clamp01(1f - t * 1.15f) * 0.88f);
            }
            if (t >= 1f) Destroy(gameObject);
        }
    }

    // =========================================================================
    // Cutscene #2 Cinematic Void Mist Eruption:
    // - Beat 2: Creeping hairline socket fissures + rolling low-alpha obsidian smoke + soft violet core glow
    // - Beat 3: Billowing dark indigo-black smoke column + thin crackling branching arc-lightning filaments!
    // =========================================================================
    public sealed class Map1BSocketGeyserRunner : MonoBehaviour
    {
        private float _duration;
        private Map1BSwordGladeAssetLibrary _lib;
        private SpriteRenderer _crackSr;
        private SpriteRenderer _coreGlowSr;
        private readonly List<LineRenderer> _arcCores = new List<LineRenderer>();
        private readonly List<LineRenderer> _arcGlows = new List<LineRenderer>();
        private float _elapsed;
        private float _smokeTimer;
        private float _arcRefreshTimer;

        public void Init(float duration, Map1BSwordGladeAssetLibrary lib)
        {
            _duration = Mathf.Max(1.4f, duration);
            _lib = lib;
            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            // Hairline dark-violet spiderweb socket fissure
            GameObject crackGo = new GameObject("SocketFissure");
            crackGo.transform.SetParent(transform, false);
            crackGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            crackGo.transform.localScale = new Vector3(0.75f, 0.52f, 1f);
            _crackSr = crackGo.AddComponent<SpriteRenderer>();
            _crackSr.sprite = Map1BTelegraphVfx.GetCrackDecalSprite();
            _crackSr.sharedMaterial = unlit;
            _crackSr.sortingLayerName = "AtmosphereFX";
            _crackSr.sortingOrder = 16;
            _crackSr.color = new Color(1f, 1f, 1f, 0f);

            // Soft additive violet inner core glow
            GameObject glowGo = new GameObject("SocketVioletCoreGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            glowGo.transform.localScale = new Vector3(0.90f, 0.65f, 1f);
            _coreGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _coreGlowSr.sprite = (lib != null && lib.vfxSanctuaryRadialGlow != null)
                ? lib.vfxSanctuaryRadialGlow
                : Map1BTelegraphVfx.GetSoftDiscSprite();
            _coreGlowSr.sharedMaterial = additive;
            _coreGlowSr.sortingLayerName = "AtmosphereFX";
            _coreGlowSr.sortingOrder = 17;
            _coreGlowSr.color = Color.clear;

            // 3 delicate, crackling thin jagged branching arc-lightning filaments (NOT MS Paint thick zigzags!)
            for (int i = 0; i < 3; i++)
            {
                GameObject gGo = new GameObject($"ArcFilamentGlow_{i}");
                gGo.transform.SetParent(transform, false);
                LineRenderer gl = gGo.AddComponent<LineRenderer>();
                gl.useWorldSpace = false;
                gl.positionCount = 8;
                gl.startWidth = 0.085f;
                gl.endWidth = 0.022f;
                gl.sharedMaterial = additive;
                gl.sortingLayerName = "AtmosphereFX";
                gl.sortingOrder = 20;
                gl.startColor = Color.clear;
                gl.endColor = Color.clear;
                _arcGlows.Add(gl);

                GameObject cGo = new GameObject($"ArcFilamentCore_{i}");
                cGo.transform.SetParent(transform, false);
                LineRenderer cl = cGo.AddComponent<LineRenderer>();
                cl.useWorldSpace = false;
                cl.positionCount = 8;
                cl.startWidth = 0.030f;
                cl.endWidth = 0.008f;
                cl.sharedMaterial = additive;
                cl.sortingLayerName = "AtmosphereFX";
                cl.sortingOrder = 21;
                cl.startColor = Color.clear;
                cl.endColor = Color.clear;
                _arcCores.Add(cl);
            }

            // Immediate punchy dark indigo smoke eruption + stone chip burst the instant the empty socket cracks open!
            Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                transform.position + new Vector3(0f, 0.16f, 0f),
                new Color(0.08f, 0.03f, 0.14f, 0.64f),
                new Color(0.28f, 0.12f, 0.42f, 0.52f),
                10, 0.85f, 3.2f, 0.96f, 0.82f, 1.48f, lib, "AtmosphereFX", 18);
            Map1BTelegraphVfx.SpawnStonePebbleBurst(transform.position + new Vector3(0f, 0.08f, 0f), 6, 0.9f, 2.4f, lib);
            Map1BTelegraphVfx.SpawnSoftSparkBurst(
                transform.position + new Vector3(0f, 0.20f, 0f),
                new Color(0.84f, 0.68f, 1.0f, 0.84f), Map1BTelegraphVfx.VoidAmethyst,
                8, 0.9f, 2.8f, 0.55f, 0.14f, 0.28f, lib);
        }

        private void RegenerateCracklingFilaments(float intensity, float heightScale)
        {
            for (int i = 0; i < _arcCores.Count; i++)
            {
                LineRenderer cl = _arcCores[i];
                LineRenderer gl = _arcGlows[i];
                if (cl == null || gl == null) continue;

                float leanX = (i == 0 ? -0.34f : (i == 1 ? 0.34f : 0.04f)) + UnityEngine.Random.Range(-0.18f, 0.18f);
                float maxH = Mathf.Lerp(1.35f, 3.55f, heightScale) * (i == 2 ? 1.18f : 0.92f);
                Vector3[] pts = new Vector3[8];
                float curX = UnityEngine.Random.Range(-0.10f, 0.10f);
                for (int k = 0; k < 8; k++)
                {
                    float f = k / 7f;
                    if (k > 0) curX += leanX * 0.14f + UnityEngine.Random.Range(-0.22f, 0.22f) * (0.4f + f);
                    pts[k] = new Vector3(curX, f * maxH, 0f);
                }
                cl.SetPositions(pts);
                gl.SetPositions(pts);

                Color coreCol = new Color(0.95f, 0.89f, 1.0f, intensity * 0.85f);
                Color coreEnd = new Color(0.76f, 0.56f, 0.96f, 0f);
                Color glowCol = new Color(0.48f, 0.24f, 0.72f, intensity * 0.52f);
                Color glowEnd = new Color(0.30f, 0.12f, 0.48f, 0f);
                cl.startColor = coreCol; cl.endColor = coreEnd;
                gl.startColor = glowCol; gl.endColor = glowEnd;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float fade = t > 0.78f ? (1f - t) / 0.22f : Mathf.Clamp01(t / 0.14f);
            bool inEruption = _elapsed >= 0.92f;

            // Hairline fissures steadily creeping outward
            if (_crackSr != null)
            {
                float sc = Mathf.Lerp(0.65f, 1.65f, Mathf.Clamp01(t * 1.8f));
                _crackSr.transform.localScale = new Vector3(sc, sc * 0.72f, 1f);
                _crackSr.color = new Color(1f, 1f, 1f, fade * 0.88f);
            }

            if (_coreGlowSr != null)
            {
                float gs = Mathf.Lerp(0.75f, inEruption ? 1.55f : 1.10f, t);
                _coreGlowSr.transform.localScale = new Vector3(gs, gs * 0.76f, 1f);
                _coreGlowSr.color = new Color(0.54f, 0.26f, 0.78f, fade * (inEruption ? 0.62f : 0.40f));
            }

            // Refresh crackling filaments at ~14Hz during the Beat 3 billowing Void Mist pillar
            _arcRefreshTimer -= dt;
            if (_arcRefreshTimer <= 0f)
            {
                _arcRefreshTimer = 0.072f;
                float arcIntensity = inEruption ? fade : fade * 0.28f;
                float hScale = inEruption ? Mathf.Clamp01((_elapsed - 0.92f) / 0.45f) : 0.25f;
                RegenerateCracklingFilaments(arcIntensity, hScale);
            }

            // Rolling dark obsidian-indigo smoke puffs -> taller, denser billowing vertical column
            _smokeTimer -= dt;
            if (_smokeTimer <= 0f && t < 0.86f)
            {
                _smokeTimer = inEruption ? 0.06f : 0.11f;
                int puffCount = inEruption ? 5 : 3;
                float speedMax = inEruption ? 4.8f : 2.1f;
                Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                    transform.position + new Vector3(0f, 0.16f, 0f),
                    new Color(0.08f, 0.03f, 0.14f, inEruption ? 0.62f : 0.46f),
                    new Color(0.30f, 0.14f, 0.46f, inEruption ? 0.50f : 0.36f),
                    puffCount, 0.55f, speedMax, 0.86f, 0.74f, inEruption ? 1.46f : 1.10f, _lib, "AtmosphereFX", 18);

                if (inEruption)
                {
                    Map1BTelegraphVfx.SpawnSoftSparkBurst(
                        transform.position + new Vector3(0f, 0.35f, 0f),
                        new Color(0.90f, 0.80f, 1.0f, 0.82f), Map1BTelegraphVfx.VoidAmethyst,
                        3, 1.6f, 4.2f, 0.52f, 0.12f, 0.24f, _lib);
                }
            }

            if (t >= 1f) Destroy(gameObject);
        }
    }

    // =========================================================================
    // Cutscene #2 Shadowy Low-Hugging Smoky Mist Tendril (#1E0A2C -> #6B329B, NO Pink Tubes!)
    // =========================================================================
    public sealed class Map1BMistTendrilRunner : MonoBehaviour
    {
        private Vector3 _p0;
        private Vector3 _p1;
        private Vector3 _p2;
        private float _dur;
        private Map1BSwordGladeAssetLibrary _lib;
        private Action _onArrive;
        private LineRenderer _smokeRibbonLr;
        private LineRenderer _violetThreadLr;
        private SpriteRenderer _headPuffSr;
        private readonly Vector3[] _pts = new Vector3[16];
        private float _elapsed;
        private float _smokeTimer;

        public void Init(Vector3 start, Vector3 target, float dur, Map1BSwordGladeAssetLibrary lib, Action onArrive)
        {
            _p0 = start;
            _p2 = target;
            _dur = Mathf.Max(0.45f, dur);
            _lib = lib;
            _onArrive = onArrive;

            // Low-hugging sweeping ground curve (subtle arc, NOT high neon pipes!)
            Vector3 mid = (_p0 + _p2) * 0.5f;
            Vector2 perp = Vector2.Perpendicular(((Vector2)(_p2 - _p0)).normalized);
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _p1 = mid + (Vector3)(perp * (side * 1.45f)) + new Vector3(0f, 0.55f, 0f);

            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;

            // Tapered shadowy deep-indigo smoky mist ribbon (#1E0A2C -> transparent tail)
            _smokeRibbonLr = gameObject.AddComponent<LineRenderer>();
            _smokeRibbonLr.useWorldSpace = true;
            _smokeRibbonLr.positionCount = _pts.Length;
            _smokeRibbonLr.startWidth = 0.28f;
            _smokeRibbonLr.endWidth = 0.02f;
            _smokeRibbonLr.numCapVertices = 3;
            _smokeRibbonLr.sharedMaterial = unlit;
            _smokeRibbonLr.sortingLayerName = "AtmosphereFX";
            _smokeRibbonLr.sortingOrder = 18;
            _smokeRibbonLr.startColor = new Color(0.118f, 0.039f, 0.173f, 0.72f); // #1E0A2C
            _smokeRibbonLr.endColor = new Color(0.118f, 0.039f, 0.173f, 0.0f);

            // Wispy soft-additive dusty-violet inner energy filament (#6B329B -> transparent)
            GameObject coreGo = new GameObject("TendrilMistFilament");
            coreGo.transform.SetParent(transform, false);
            _violetThreadLr = coreGo.AddComponent<LineRenderer>();
            _violetThreadLr.useWorldSpace = true;
            _violetThreadLr.positionCount = _pts.Length;
            _violetThreadLr.startWidth = 0.11f;
            _violetThreadLr.endWidth = 0.01f;
            _violetThreadLr.numCapVertices = 2;
            _violetThreadLr.sharedMaterial = additive;
            _violetThreadLr.sortingLayerName = "AtmosphereFX";
            _violetThreadLr.sortingOrder = 19;
            _violetThreadLr.startColor = new Color(0.420f, 0.196f, 0.608f, 0.62f); // #6B329B
            _violetThreadLr.endColor = new Color(0.420f, 0.196f, 0.608f, 0.0f);

            // Soft swirling smoke head puff (NO solid pink orb!)
            _headPuffSr = gameObject.AddComponent<SpriteRenderer>();
            _headPuffSr.sprite = (lib != null && lib.vfxVoidMistWisp != null) ? lib.vfxVoidMistWisp : Map1BTelegraphVfx.GetSoftDiscSprite();
            _headPuffSr.sharedMaterial = unlit;
            _headPuffSr.sortingLayerName = "AtmosphereFX";
            _headPuffSr.sortingOrder = 20;
            _headPuffSr.color = new Color(0.24f, 0.10f, 0.36f, 0.78f);
            transform.localScale = new Vector3(0.68f, 0.68f, 1f);

            for (int i = 0; i < _pts.Length; i++) _pts[i] = _p0;
            _smokeRibbonLr.SetPositions(_pts);
            _violetThreadLr.SetPositions(_pts);
        }

        private Vector3 SampleGroundMistCurve(float t)
        {
            float ease = t * t * (3f - 2f * t);
            Vector3 a = Vector3.Lerp(_p0, _p1, ease);
            Vector3 b = Vector3.Lerp(_p1, _p2, ease);
            Vector3 p = Vector3.Lerp(a, b, ease);
            float snake = Mathf.Sin(t * 14f + _elapsed * 10f) * 0.14f * Mathf.Sin(t * Mathf.PI);
            return p + new Vector3(0f, snake, 0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _dur);
            transform.position = SampleGroundMistCurve(t);
            transform.Rotate(0f, 0f, 145f * dt);

            for (int i = 0; i < _pts.Length; i++)
            {
                float st = Mathf.Clamp01(t - i * 0.032f);
                _pts[i] = SampleGroundMistCurve(st);
            }
            if (_smokeRibbonLr != null) _smokeRibbonLr.SetPositions(_pts);
            if (_violetThreadLr != null) _violetThreadLr.SetPositions(_pts);

            // Continuous trailing dark-indigo smoke puffs + faint lavender ember specks
            _smokeTimer -= dt;
            if (_smokeTimer <= 0f)
            {
                _smokeTimer = 0.065f;
                Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                    transform.position,
                    new Color(0.118f, 0.039f, 0.173f, 0.44f),
                    new Color(0.36f, 0.17f, 0.52f, 0.34f),
                    2, 0.15f, 0.65f, 0.52f, 0.45f, 0.78f, _lib, "AtmosphereFX", 17);
                Map1BTelegraphVfx.SpawnSoftSparkBurst(
                    transform.position,
                    new Color(0.76f, 0.54f, 0.96f, 0.68f), Map1BTelegraphVfx.VoidAmethyst,
                    1, 0.2f, 0.9f, 0.34f, 0.10f, 0.18f, _lib);
            }

            if (t >= 1f)
            {
                Map1BTelegraphVfx.SpawnVoidVortexCrack(_p2, 1.35f, _lib);
                if (_onArrive != null) _onArrive.Invoke();
                Destroy(gameObject);
            }
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    // =========================================================================
    // Cutscene #2 Beat 4: Layered Counter-Rotating Wispy Ground Smoke Vortex (NO Flat Purple Oval!)
    // =========================================================================
    public sealed class Map1BVoidVortexRunner : MonoBehaviour
    {
        private float _duration;
        private SpriteRenderer _swirlBaseSr;
        private SpriteRenderer _swirlUpperSr;
        private SpriteRenderer _dustRingSr;
        private float _elapsed;

        public void Init(float duration, Map1BSwordGladeAssetLibrary lib)
        {
            _duration = Mathf.Max(0.65f, duration);
            Material unlit = Map1BTelegraphVfx.UnlitMat;
            Material additive = Map1BTelegraphVfx.SoftAdditiveMat;
            Sprite swirlSp = (lib != null && lib.vfxSwirlVortexFog != null)
                ? lib.vfxSwirlVortexFog
                : Map1BTelegraphVfx.GetCrackDecalSprite();
            float nativeD = swirlSp != null ? (swirlSp.rect.width / Mathf.Max(1f, swirlSp.pixelsPerUnit)) : 2f;
            float sc = 2.35f / Mathf.Max(0.1f, nativeD);

            // Layer 1: Dark obsidian swirling smoke vortex hugging the ground
            GameObject baseGo = new GameObject("VortexSmokeBase");
            baseGo.transform.SetParent(transform, false);
            baseGo.transform.localScale = new Vector3(sc, sc * 0.72f, 1f);
            _swirlBaseSr = baseGo.AddComponent<SpriteRenderer>();
            _swirlBaseSr.sprite = swirlSp;
            _swirlBaseSr.sharedMaterial = unlit;
            _swirlBaseSr.sortingLayerName = "AtmosphereFX";
            _swirlBaseSr.sortingOrder = 10;
            _swirlBaseSr.color = new Color(1f, 1f, 1f, 0.88f);

            // Layer 2: Counter-rotating wispy smoky plum swirl slightly tighter
            GameObject upGo = new GameObject("VortexSmokeUpper");
            upGo.transform.SetParent(transform, false);
            upGo.transform.localScale = new Vector3(sc * 0.78f, sc * 0.56f, 1f);
            _swirlUpperSr = upGo.AddComponent<SpriteRenderer>();
            _swirlUpperSr.sprite = swirlSp;
            _swirlUpperSr.sharedMaterial = additive;
            _swirlUpperSr.sortingLayerName = "AtmosphereFX";
            _swirlUpperSr.sortingOrder = 11;
            _swirlUpperSr.color = new Color(0.62f, 0.36f, 0.86f, 0.44f);

            // Muted expanding dust impact ring
            GameObject dustGo = new GameObject("VortexDustWave");
            dustGo.transform.SetParent(transform, false);
            _dustRingSr = dustGo.AddComponent<SpriteRenderer>();
            _dustRingSr.sprite = Map1BTelegraphVfx.GetRitualRingCrispSprite(lib);
            _dustRingSr.sharedMaterial = unlit;
            _dustRingSr.sortingLayerName = "AtmosphereFX";
            _dustRingSr.sortingOrder = 9;
            _dustRingSr.color = new Color(0.32f, 0.24f, 0.38f, 0.45f);

            // Swirling smoke puffs + tiny stone dust on impact
            Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                transform.position + new Vector3(0f, 0.16f, 0f),
                new Color(0.11f, 0.05f, 0.18f, 0.50f), new Color(0.34f, 0.16f, 0.48f, 0.38f),
                9, 0.5f, 1.9f, 0.68f, 0.55f, 0.98f, lib, "AtmosphereFX", 16);
            Map1BTelegraphVfx.SpawnStonePebbleBurst(transform.position + new Vector3(0f, 0.10f, 0f), 5, 0.8f, 2.0f, lib);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float fadeIn = Mathf.Clamp01(t / 0.15f);
            float fadeOut = t > 0.58f ? Mathf.Clamp01(1f - (t - 0.58f) / 0.42f) : 1f;
            float alpha = fadeIn * fadeOut;

            if (_swirlBaseSr != null)
            {
                _swirlBaseSr.transform.Rotate(0f, 0f, 95f * dt);
                _swirlBaseSr.color = new Color(1f, 1f, 1f, alpha * 0.88f);
            }
            if (_swirlUpperSr != null)
            {
                _swirlUpperSr.transform.Rotate(0f, 0f, -140f * dt);
                _swirlUpperSr.color = new Color(0.62f, 0.36f, 0.86f, alpha * 0.46f);
            }
            if (_dustRingSr != null && _dustRingSr.sprite != null)
            {
                float nativeD = _dustRingSr.sprite.rect.width / Mathf.Max(1f, _dustRingSr.sprite.pixelsPerUnit);
                float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 2.2f), 3f);
                float sc = Mathf.Lerp(0.8f, 2.6f, ease) / Mathf.Max(0.1f, nativeD);
                _dustRingSr.transform.localScale = new Vector3(sc, sc * 0.72f, 1f);
                _dustRingSr.color = new Color(0.30f, 0.22f, 0.36f, Mathf.Clamp01(1f - t * 2.4f) * 0.42f);
            }
            if (t >= 1f) Destroy(gameObject);
        }

        private void OnDestroy() => Map1BTelegraphVfx.UnregisterActive(gameObject);
    }

    /// <summary>
    /// Attached to Welcome Battle enemies so they smoothly rise out of the swirling dark ground vortex dripping mist.
    /// </summary>
    public sealed class Map1BWelcomeEnemyEmerge : MonoBehaviour
    {
        private Vector3 _targetPos;
        private Vector3 _targetScale;
        private float _emergeDur;
        private float _elapsed;
        private float _dripTimer;
        private bool _emerging;
        private Map1BSwordGladeAssetLibrary _lib;

        public void BeginEmerge(Vector3 groundPos, float duration, Map1BSwordGladeAssetLibrary lib = null)
        {
            _targetPos = groundPos;
            _targetScale = transform.localScale;
            _emergeDur = Mathf.Max(0.28f, duration);
            _lib = lib;
            _elapsed = 0f;
            _dripTimer = 0.05f;
            _emerging = true;
            transform.position = _targetPos + new Vector3(0f, -0.32f, 0f);
            transform.localScale = _targetScale * 0.32f;
        }

        private void Update()
        {
            if (!_emerging) return;
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _emergeDur);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            float hop = Mathf.Sin(t * Mathf.PI) * 0.42f;
            transform.position = _targetPos + new Vector3(0f, Mathf.Lerp(-0.32f, 0f, ease) + hop, 0f);
            transform.localScale = Vector3.Lerp(_targetScale * 0.32f, _targetScale, ease);

            _dripTimer -= dt;
            if (_dripTimer <= 0f && t < 0.85f)
            {
                _dripTimer = 0.14f;
                Map1BTelegraphVfx.SpawnMistWispBurstParticles(
                    transform.position + new Vector3(0f, 0.25f, 0f),
                    new Color(0.12f, 0.05f, 0.18f, 0.42f), new Color(0.32f, 0.15f, 0.46f, 0.30f),
                    2, 0.12f, 0.45f, 0.42f, 0.32f, 0.56f, _lib, "AtmosphereFX", 16);
            }

            if (t >= 1f)
            {
                _emerging = false;
                transform.position = _targetPos;
                transform.localScale = _targetScale;
            }
        }
    }
}
