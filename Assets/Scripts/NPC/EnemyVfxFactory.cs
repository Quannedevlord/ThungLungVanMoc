using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum EnemyTelegraphShape
    {
        Circle = 0,
        LungeLane = 1
    }

    /// <summary>
    /// Shared procedural crisp pixel-art VFX factory for enemy telegraphs, skill attacks, and spawn rifts.
    /// All generated textures use FilterMode.Point with zero allocations after first cache warm-up.
    /// </summary>
    public static class EnemyVfxFactory
    {
        private static Sprite _circleOutlineSprite;
        private static Sprite _circleFillSprite;
        private static Sprite _laneOutlineSprite;
        private static Sprite _laneFillSprite;
        private static Sprite _shockwaveRingSprite;
        private static Sprite _clawArcSprite;
        private static Sprite _spikeShardSprite;
        private static Sprite _summonCircleSprite;
        private static Sprite _summonBeamSprite;
        private static Sprite _pixelDotSprite;
        private static Material _unlitSpriteMat;

        private static readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private static readonly List<Sprite> _ownedSprites = new List<Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _circleOutlineSprite = null;
            _circleFillSprite = null;
            _laneOutlineSprite = null;
            _laneFillSprite = null;
            _shockwaveRingSprite = null;
            _clawArcSprite = null;
            _spikeShardSprite = null;
            _summonCircleSprite = null;
            _summonBeamSprite = null;
            _pixelDotSprite = null;
            _unlitSpriteMat = null;
            _ownedTextures.Clear();
            _ownedSprites.Clear();
        }

        public static Material UnlitSpriteMaterial
        {
            get
            {
                if (_unlitSpriteMat == null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (s == null) s = Shader.Find("Sprites/Default");
                    if (s != null) _unlitSpriteMat = new Material(s);
                }
                return _unlitSpriteMat;
            }
        }

        public static Sprite PixelDotSprite => _pixelDotSprite != null ? _pixelDotSprite : (_pixelDotSprite = BuildPixelDot());
        private static Sprite CircleOutlineSprite => _circleOutlineSprite != null ? _circleOutlineSprite : (_circleOutlineSprite = BuildDashedCircleSprite(64, isFill: false));
        private static Sprite CircleFillSprite => _circleFillSprite != null ? _circleFillSprite : (_circleFillSprite = BuildDashedCircleSprite(64, isFill: true));
        private static Sprite LaneOutlineSprite
        {
            get
            {
                if (_laneOutlineSprite == null)
                {
                    Map1BSwordGladeAssetLibrary lib = Map1BSwordGladeAssetLibrary.LoadOptional();
                    if (lib != null && lib.vfxWolfClawTelegraph != null)
                        _laneOutlineSprite = lib.vfxWolfClawTelegraph;
                    else
                        _laneOutlineSprite = BuildLaneSprite(128, 48, isFill: false);
                }
                return _laneOutlineSprite;
            }
        }
        private static Sprite LaneFillSprite => _laneFillSprite != null ? _laneFillSprite : (_laneFillSprite = BuildLaneSprite(128, 48, isFill: true));
        private static Sprite ShockwaveRingSprite => _shockwaveRingSprite != null ? _shockwaveRingSprite : (_shockwaveRingSprite = BuildShockwaveRingSprite(96));
        private static Sprite ClawArcSprite => _clawArcSprite != null ? _clawArcSprite : (_clawArcSprite = BuildClawSlashSprite(64));
        private static Sprite SpikeShardSprite => _spikeShardSprite != null ? _spikeShardSprite : (_spikeShardSprite = BuildSpikeShardSprite(16));
        private static Sprite SummonCircleSprite => _summonCircleSprite != null ? _summonCircleSprite : (_summonCircleSprite = BuildSummonCircleSprite(64));
        private static Sprite SummonBeamSprite => _summonBeamSprite != null ? _summonBeamSprite : (_summonBeamSprite = BuildSummonBeamSprite(32, 64));

        public static EnemyAttackTelegraph SpawnTelegraph(
            Transform owner,
            EnemyTelegraphShape shape,
            Vector3 worldOrigin,
            Vector2 direction,
            float radiusOrLength,
            float width,
            float duration,
            Color baseColor)
        {
            GameObject go = new GameObject("VFX_EnemyTelegraph");
            go.transform.position = worldOrigin;
            EnemyAttackTelegraph tel = go.AddComponent<EnemyAttackTelegraph>();
            tel.Init(owner, shape, direction, radiusOrLength, width, duration, baseColor,
                shape == EnemyTelegraphShape.Circle ? CircleOutlineSprite : LaneOutlineSprite,
                shape == EnemyTelegraphShape.Circle ? CircleFillSprite : LaneFillSprite);
            return tel;
        }

        public static void SpawnSummonRiftVfx(Vector3 worldPos, float duration, Color primaryColor, Color accentColor, float scale = 1.0f)
        {
            GameObject go = new GameObject("VFX_EnemySummonRift");
            go.transform.position = worldPos;
            EnemySummonRiftVfx fx = go.AddComponent<EnemySummonRiftVfx>();
            fx.Init(duration, primaryColor, accentColor, scale, SummonCircleSprite, SummonBeamSprite, PixelDotSprite);
        }

        public static void SpawnSlimeBurstVfx(Vector3 worldPos, float radius)
        {
            GameObject go = new GameObject("VFX_SlimeSpikeBurst");
            go.transform.position = worldPos + new Vector3(0f, 0.08f, 0f);
            SlimeBurstVfxRunner fx = go.AddComponent<SlimeBurstVfxRunner>();
            fx.Init(radius, ShockwaveRingSprite, SpikeShardSprite, PixelDotSprite);
        }

        public static void SpawnWolfClawVfx(Vector3 worldPos, Vector2 dir, float reach)
        {
            GameObject go = new GameObject("VFX_WolfClawSlash");
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            go.transform.position = worldPos + (Vector3)(d * (reach * 0.42f)) + new Vector3(0f, 0.24f, 0f);
            WolfClawVfxRunner fx = go.AddComponent<WolfClawVfxRunner>();
            fx.Init(d, reach, ClawArcSprite, PixelDotSprite);
        }

        public static void SpawnBossShockwaveVfx(Vector3 worldPos, float radius)
        {
            GameObject go = new GameObject("VFX_BossRunicShockwave");
            go.transform.position = worldPos + new Vector3(0f, 0.06f, 0f);
            BossShockwaveVfxRunner fx = go.AddComponent<BossShockwaveVfxRunner>();
            fx.Init(radius, ShockwaveRingSprite, SpikeShardSprite, PixelDotSprite);

            if (CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.20f, 0.24f);
            }
        }

        public static void SpawnBossCleaveVfx(Vector3 worldPos, Vector2 dir, float length, float width)
        {
            GameObject go = new GameObject("VFX_BossArcaneCleave");
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            go.transform.position = worldPos + (Vector3)(d * (length * 0.45f)) + new Vector3(0f, 0.30f, 0f);
            BossCleaveVfxRunner fx = go.AddComponent<BossCleaveVfxRunner>();
            fx.Init(d, length, width, ClawArcSprite, SpikeShardSprite, PixelDotSprite);

            if (CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerCameraShake(d, 0.14f, 0.16f);
            }
        }

        private static Sprite MakeSprite(Texture2D tex, Vector2 pivot, float ppu = 64f)
        {
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static Sprite BuildPixelDot()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    bool corner = (x == 0 || x == 3) && (y == 0 || y == 3);
                    cols[y * 4 + x] = corner ? Color.clear : Color.white;
                }
            }
            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite BuildDashedCircleSprite(int size, bool isFill)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rOuter = half - 1.0f;
            float rInner = rOuter - 2.6f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;

                    if (isFill)
                    {
                        if (d <= rOuter - 1.2f)
                        {
                            float edge = Mathf.Clamp01(d / (rOuter - 1.2f));
                            float a = Mathf.Lerp(0.18f, 0.62f, edge * edge);
                            c = new Color(1f, 1f, 1f, a);
                        }
                    }
                    else
                    {
                        if (d <= rOuter && d >= rInner)
                        {
                            float ang = Mathf.Atan2(dy, dx);
                            int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (Mathf.PI * 2f)) * 24f);
                            bool solidRim = d >= rOuter - 1.2f;
                            if (solidRim || (seg % 2 == 0))
                            {
                                c = new Color(1f, 1f, 1f, solidRim ? 0.96f : 0.72f);
                            }
                        }
                    }

                    cols[y * size + x] = c;
                }
            }

            tex.SetPixels(cols);
            // PPU = size so world diameter at scale (1,1) = 1.0 unit!
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildLaneSprite(int widthPx, int heightPx, bool isFill)
        {
            // Refined ground-etched deep-crimson directional claw/dash streak telegraph (NO flat pale-pink sticky note!)
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            Color[] cols = new Color[widthPx * heightPx];
            float cy = (heightPx - 1) * 0.5f;

            for (int y = 0; y < heightPx; y++)
            {
                float ny = (y - cy) / Mathf.Max(1f, heightPx * 0.44f);
                float ady = Mathf.Abs(ny);
                for (int x = 0; x < widthPx; x++)
                {
                    float nx = x / (float)(widthPx - 1);
                    float baseTaper = Mathf.SmoothStep(0f, 0.10f, nx);
                    float tipTaper = Mathf.SmoothStep(1f, 0.80f, nx);
                    float halfBand = Mathf.Lerp(0.55f, 0.90f, Mathf.SmoothStep(0f, 0.24f, nx))
                                   * Mathf.Lerp(1.0f, 0.34f, Mathf.SmoothStep(0.76f, 1.0f, nx));

                    Color c = Color.clear;
                    if (ady <= halfBand + 0.10f)
                    {
                        if (isFill)
                        {
                            float inner = Mathf.SmoothStep(halfBand, halfBand * 0.25f, ady);
                            float a = inner * Mathf.Lerp(0.18f, 0.44f, nx) * baseTaper * tipTaper;
                            if (a > 0.01f) c = new Color(1f, 1f, 1f, a);
                        }
                        else
                        {
                            // 3 tapered claw-dash streaks + subtle dark ground etch + fang chevron tip
                            float clawA = 0f;
                            float[] lanes = { -0.44f, 0f, 0.44f };
                            for (int l = 0; l < lanes.Length; l++)
                            {
                                float ly = lanes[l] * Mathf.Lerp(0.65f, 1f, nx) * Mathf.Lerp(1f, 0.28f, Mathf.SmoothStep(0.74f, 1f, nx));
                                float dc = Mathf.Abs(ny - ly);
                                float cw = (l == 1 ? 0.075f : 0.055f);
                                float cv = Mathf.Exp(-Mathf.Pow(dc / cw, 2f)) * baseTaper * Mathf.SmoothStep(0.99f, 0.84f, nx);
                                if (cv > clawA) clawA = cv;
                            }
                            float bd = Mathf.Abs(ady - halfBand * 0.88f);
                            float borderA = Mathf.Exp(-Mathf.Pow(bd / 0.06f, 2f)) * 0.72f * baseTaper * Mathf.SmoothStep(1f, 0.86f, nx);
                            float chevX = 0.94f - ady * 0.22f;
                            float chevA = nx > 0.70f ? Mathf.Exp(-Mathf.Pow((nx - chevX) / 0.025f, 2f)) * 0.92f * Mathf.SmoothStep(0.72f, 0f, ady) : 0f;
                            float etch = Mathf.SmoothStep(halfBand + 0.06f, halfBand * 0.30f, ady) * 0.24f * baseTaper * tipTaper;
                            float a = Mathf.Clamp01(etch + clawA * 0.72f + borderA * 0.70f + chevA);
                            if (a > 0.01f)
                            {
                                float hot = Mathf.Clamp01(chevA * 0.9f + clawA * 0.65f);
                                Color col = Color.Lerp(new Color(0.16f, 0.06f, 0.18f, 1f), Color.Lerp(new Color(0.74f, 0.15f, 0.25f, 1f), new Color(1f, 0.44f, 0.52f, 1f), hot), Mathf.Clamp01(clawA + borderA + chevA + 0.15f));
                                c = new Color(col.r, col.g, col.b, a);
                            }
                        }
                    }
                    cols[y * widthPx + x] = c;
                }
            }

            tex.SetPixels(cols);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0f, 0.5f), widthPx, 0, SpriteMeshType.FullRect);
            _ownedTextures.Add(tex);
            _ownedSprites.Add(sp);
            return sp;
        }

        private static Sprite BuildShockwaveRingSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float rOuter = half - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;

                    if (d <= rOuter && d >= rOuter - 7.5f)
                    {
                        float t = (rOuter - d) / 7.5f; // 0 at outer bright crest, 1 at inner fade
                        float ang = Mathf.Atan2(dy, dx);
                        float jagged = Mathf.Sin(ang * 12f) * 1.1f;
                        if (d <= rOuter + jagged * 0.45f)
                        {
                            float a = t < 0.28f ? 1.0f : Mathf.Clamp01(1.0f - (t - 0.28f) / 0.72f);
                            c = new Color(1f, 1f, 1f, a);
                        }
                    }
                    else if (Mathf.Abs(d - (rOuter - 12f)) <= 1.2f)
                    {
                        // Inner runic tick ring
                        float ang = Mathf.Atan2(dy, dx);
                        int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (Mathf.PI * 2f)) * 16f);
                        if (seg % 2 == 0) c = new Color(1f, 1f, 1f, 0.72f);
                    }

                    cols[y * size + x] = c;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildClawSlashSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] cols = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    cols[y * size + x] = Color.clear;
                }
            }

            // Draw 3 sweeping crescent claw arcs facing +X
            float[] offsetsY = { -11f, 0f, 11f };
            float[] radii = { 17f, 22f, 17f };
            for (int b = 0; b < 3; b++)
            {
                float cy = half + offsetsY[b] * 0.45f;
                float cx = half - 10f;
                float r = radii[b];
                for (int s = 0; s <= 48; s++)
                {
                    float t = s / 48f;
                    float ang = Mathf.Lerp(-1.12f, 1.12f, t);
                    float px = cx + Mathf.Cos(ang) * r;
                    float py = cy + Mathf.Sin(ang) * (r * 0.88f);
                    float thick = Mathf.Sin(t * Mathf.PI) * (b == 1 ? 2.6f : 2.0f);
                    int it = Mathf.CeilToInt(thick);
                    for (int dy = -it; dy <= it; dy++)
                    {
                        for (int dx = -it; dx <= it; dx++)
                        {
                            if (dx * dx + dy * dy > thick * thick) continue;
                            int ix = Mathf.RoundToInt(px + dx);
                            int iy = Mathf.RoundToInt(py + dy);
                            if (ix < 0 || ix >= size || iy < 0 || iy >= size) continue;
                            float core = (dx >= 0 && Mathf.Abs(dy) <= 1) ? 1.0f : 0.72f;
                            cols[iy * size + ix] = new Color(1f, 1f, 1f, Mathf.Max(cols[iy * size + ix].a, core));
                        }
                    }
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildSpikeShardSprite(int size)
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
                    // Sharp horizontal diamond shard pointing +X
                    float d = (nx >= 0f ? nx * 1.0f : -nx * 1.9f) + Mathf.Abs(ny) * 2.4f;
                    cols[y * size + x] = d <= 1.0f ? Color.white : Color.clear;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite BuildSummonCircleSprite(int size)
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

                    if (Mathf.Abs(d - rOuter) <= 1.3f)
                    {
                        c = new Color(1f, 1f, 1f, 0.95f);
                    }
                    else if (Mathf.Abs(d - (rOuter - 6f)) <= 1.1f)
                    {
                        int seg = Mathf.FloorToInt(((ang + Mathf.PI) / (Mathf.PI * 2f)) * 12f);
                        if (seg % 2 == 0) c = new Color(1f, 1f, 1f, 0.85f);
                    }
                    else if (d < rOuter - 7f)
                    {
                        // Inner 6-point rune star rays + soft swirling center
                        float star = Mathf.Abs(Mathf.Sin(ang * 3f));
                        bool ray = star > 0.92f && d > 5f;
                        float centerGlow = Mathf.Clamp01(1f - d / (rOuter - 6f));
                        float a = ray ? 0.82f : centerGlow * 0.36f;
                        if (a > 0.05f) c = new Color(1f, 1f, 1f, a);
                    }

                    cols[y * size + x] = c;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildSummonBeamSprite(int widthPx, int heightPx)
        {
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            Color[] cols = new Color[widthPx * heightPx];
            float halfX = (widthPx - 1) * 0.5f;

            for (int y = 0; y < heightPx; y++)
            {
                float ny = (float)y / (heightPx - 1);
                float vFade = Mathf.Sin(Mathf.Clamp01(ny) * Mathf.PI * 0.85f) * (1f - ny * 0.72f);
                for (int x = 0; x < widthPx; x++)
                {
                    float nx = Mathf.Abs(x - halfX) / halfX;
                    float hFade = Mathf.Clamp01(1f - nx * nx);
                    bool pillarEdge = Mathf.Abs(nx - 0.72f) < 0.08f;
                    float a = Mathf.Clamp01((hFade * 0.55f + (pillarEdge ? 0.35f : 0f)) * vFade);
                    cols[y * widthPx + x] = a > 0.04f ? new Color(1f, 1f, 1f, a) : Color.clear;
                }
            }

            tex.SetPixels(cols);
            return MakeSprite(tex, new Vector2(0.5f, 0f), 32f);
        }
    }

    /// <summary>
    /// Live ground danger telegraph showing exact attack footprint &amp; filling timing indicator before strike lands.
    /// </summary>
    public sealed class EnemyAttackTelegraph : MonoBehaviour
    {
        private Transform _owner;
        private EnemyTelegraphShape _shape;
        private SpriteRenderer _outlineSr;
        private SpriteRenderer _fillSr;
        private float _duration;
        private float _elapsed;
        private float _radiusOrLength;
        private float _width;
        private Color _baseColor;
        private bool _followOwner;

        public void Init(
            Transform owner,
            EnemyTelegraphShape shape,
            Vector2 direction,
            float radiusOrLength,
            float width,
            float duration,
            Color baseColor,
            Sprite outlineSp,
            Sprite fillSp)
        {
            _owner = owner;
            _shape = shape;
            _radiusOrLength = Mathf.Max(0.4f, radiusOrLength);
            _width = Mathf.Max(0.4f, width);
            _duration = Mathf.Max(0.15f, duration);
            _baseColor = baseColor;
            _followOwner = (shape == EnemyTelegraphShape.Circle);

            GameObject outGo = new GameObject("Outline");
            outGo.transform.SetParent(transform, false);
            _outlineSr = outGo.AddComponent<SpriteRenderer>();
            _outlineSr.sprite = outlineSp;
            _outlineSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _outlineSr.sortingLayerName = "Props_Low";
            _outlineSr.sortingOrder = 10;

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(transform, false);
            _fillSr = fillGo.AddComponent<SpriteRenderer>();
            _fillSr.sprite = fillSp;
            _fillSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _fillSr.sortingLayerName = "Props_Low";
            _fillSr.sortingOrder = 9;

            if (_shape == EnemyTelegraphShape.Circle)
            {
                float d = _radiusOrLength * 2f;
                // Slightly foreshortened Y (0.82) for crisp 3/4 top-down ground projection
                outGo.transform.localScale = new Vector3(d, d * 0.82f, 1f);
                fillGo.transform.localScale = new Vector3(0.05f, 0.05f, 1f);
            }
            else
            {
                Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
                float outNativeH = outlineSp != null ? (outlineSp.rect.height / Mathf.Max(1f, outlineSp.pixelsPerUnit)) : 0.375f;
                float fillNativeH = fillSp != null ? (fillSp.rect.height / Mathf.Max(1f, fillSp.pixelsPerUnit)) : 0.375f;
                outGo.transform.localScale = new Vector3(_radiusOrLength, _width / Mathf.Max(0.05f, outNativeH), 1f);
                fillGo.transform.localScale = new Vector3(0.04f, _width / Mathf.Max(0.05f, fillNativeH), 1f);
            }

            UpdateVisual(0f);
        }

        public void UpdateAim(Vector3 worldOrigin, Vector2 direction)
        {
            transform.position = worldOrigin;
            if (_shape == EnemyTelegraphShape.LungeLane && direction.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        public void CancelAndDestroy()
        {
            if (this != null && gameObject != null) Destroy(gameObject);
        }

        private void Update()
        {
            if (_owner == null || !_owner.gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }

            if (_followOwner)
            {
                transform.position = _owner.position + new Vector3(0f, 0.05f, 0f);
            }

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            UpdateVisual(t);

            if (_elapsed >= _duration + 0.06f)
            {
                Destroy(gameObject);
            }
        }

        private void UpdateVisual(float t)
        {
            if (_outlineSr == null || _fillSr == null) return;

            bool finalFlash = t >= 0.82f;
            if (_shape == EnemyTelegraphShape.LungeLane)
            {
                // Preserve refined ground-etched deep-crimson claw streak colors (ZERO harsh pink sticky-note box!)
                Color streakTint = finalFlash
                    ? Color.Lerp(Color.white, new Color(1.0f, 0.82f, 0.84f, 1f), (t - 0.82f) / 0.18f)
                    : Color.white;
                streakTint.a = Mathf.Lerp(0.76f, 0.96f, t);
                _outlineSr.color = streakTint;

                Color washCol = finalFlash
                    ? new Color(0.84f, 0.18f, 0.28f, 0.38f)
                    : new Color(0.58f, 0.10f, 0.20f, Mathf.Lerp(0.14f, 0.30f, t));
                _fillSr.color = washCol;

                float eased = t * t;
                float fillNativeH = _fillSr.sprite != null ? (_fillSr.sprite.rect.height / Mathf.Max(1f, _fillSr.sprite.pixelsPerUnit)) : 0.375f;
                float curLen = Mathf.Lerp(0.12f, _radiusOrLength, eased);
                _fillSr.transform.localScale = new Vector3(curLen, _width / Mathf.Max(0.05f, fillNativeH), 1f);
                return;
            }

            // Refined deep-crimson ground-etched circle telegraph
            Color crispBase = new Color(
                Mathf.Max(_baseColor.r * 0.82f, 0.72f),
                Mathf.Min(_baseColor.g, 0.16f),
                Mathf.Min(_baseColor.b, 0.26f),
                1f);
            Color rimCol = finalFlash
                ? Color.Lerp(crispBase, new Color(1f, 0.56f, 0.62f, 1f), (t - 0.82f) / 0.18f)
                : crispBase;
            rimCol.a = Mathf.Lerp(0.74f, 0.94f, t);
            _outlineSr.color = rimCol;

            Color fillCol = finalFlash
                ? new Color(0.86f, 0.18f, 0.28f, 0.42f)
                : new Color(crispBase.r, crispBase.g, crispBase.b, Mathf.Lerp(0.18f, 0.34f, t));
            _fillSr.color = fillCol;

            float easedC = t * t;
            float curD = Mathf.Lerp(0.18f, _radiusOrLength * 2f, easedC);
            _fillSr.transform.localScale = new Vector3(curD, curD * 0.82f, 1f);
        }
    }

    /// <summary>
    /// Animated corrupted summoning portal ring + rising mist column &amp; sparks when an enemy spawns!
    /// </summary>
    public sealed class EnemySummonRiftVfx : MonoBehaviour
    {
        private SpriteRenderer _circleSr;
        private SpriteRenderer _beamSr;
        private Transform[] _motes;
        private SpriteRenderer[] _moteSrs;
        private float[] _moteAngles;
        private float[] _moteSpeeds;
        private float[] _moteRadii;
        private float _duration;
        private float _elapsed;
        private float _scale;
        private Color _primary;
        private Color _accent;

        public void Init(float duration, Color primary, Color accent, float scale, Sprite circleSp, Sprite beamSp, Sprite dotSp)
        {
            _duration = Mathf.Max(0.35f, duration);
            _scale = Mathf.Max(0.5f, scale);
            _primary = primary;
            _accent = accent;

            GameObject circleGo = new GameObject("RiftCircle");
            circleGo.transform.SetParent(transform, false);
            _circleSr = circleGo.AddComponent<SpriteRenderer>();
            _circleSr.sprite = circleSp;
            _circleSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _circleSr.sortingLayerName = "Props_Low";
            _circleSr.sortingOrder = 11;

            GameObject beamGo = new GameObject("SummonBeam");
            beamGo.transform.SetParent(transform, false);
            _beamSr = beamGo.AddComponent<SpriteRenderer>();
            _beamSr.sprite = beamSp;
            _beamSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _beamSr.sortingLayerName = "AtmosphereFX";
            _beamSr.sortingOrder = 8;

            const int moteCount = 10;
            _motes = new Transform[moteCount];
            _moteSrs = new SpriteRenderer[moteCount];
            _moteAngles = new float[moteCount];
            _moteSpeeds = new float[moteCount];
            _moteRadii = new float[moteCount];

            for (int i = 0; i < moteCount; i++)
            {
                GameObject mGo = new GameObject($"Mote_{i}");
                mGo.transform.SetParent(transform, false);
                SpriteRenderer msr = mGo.AddComponent<SpriteRenderer>();
                msr.sprite = dotSp;
                msr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                msr.sortingLayerName = "AtmosphereFX";
                msr.sortingOrder = 9;
                msr.color = (i % 2 == 0) ? _accent : _primary;
                float s = (i % 3 == 0 ? 0.9f : 0.6f) * _scale;
                mGo.transform.localScale = new Vector3(s, s, 1f);

                _motes[i] = mGo.transform;
                _moteSrs[i] = msr;
                _moteAngles[i] = (i / (float)moteCount) * Mathf.PI * 2f;
                _moteSpeeds[i] = Random.Range(2.4f, 4.4f);
                _moteRadii[i] = Random.Range(0.28f, 0.62f) * _scale;
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);

            // Open rapidly (0..0.28), hold swirling (0.28..0.75), seal smoothly (0.75..1.0)
            float env = t < 0.25f
                ? Mathf.SmoothStep(0f, 1f, t / 0.25f)
                : (t > 0.72f ? Mathf.SmoothStep(1f, 0f, (t - 0.72f) / 0.28f) : 1f);

            if (_circleSr != null)
            {
                float d = (1.35f * _scale) * Mathf.Lerp(0.35f, 1.12f, env);
                _circleSr.transform.localScale = new Vector3(d, d * 0.76f, 1f);
                _circleSr.transform.Rotate(0f, 0f, 110f * Time.deltaTime);
                Color c = _primary;
                c.a = env * 0.88f;
                _circleSr.color = c;
            }

            if (_beamSr != null)
            {
                float w = (1.15f * _scale) * Mathf.Lerp(0.45f, 1.0f, env);
                float h = (1.25f * _scale) * Mathf.Lerp(0.35f, 1.25f, Mathf.Sin(t * Mathf.PI));
                _beamSr.transform.localScale = new Vector3(w, h, 1f);
                Color bc = Color.Lerp(_primary, _accent, 0.5f);
                bc.a = env * 0.56f;
                _beamSr.color = bc;
            }

            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i] == null) continue;
                float a = _moteAngles[i] + _elapsed * _moteSpeeds[i];
                float r = _moteRadii[i] * (1.0f - t * 0.45f);
                float y = (t * 1.45f + (i % 3) * 0.14f) * _scale;
                _motes[i].localPosition = new Vector3(Mathf.Cos(a) * r, y, 0f);
                Color mc = _moteSrs[i].color;
                mc.a = env * 0.92f;
                _moteSrs[i].color = mc;
            }

            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
            }
        }
    }

    internal sealed class SlimeBurstVfxRunner : MonoBehaviour
    {
        private SpriteRenderer _ringSr;
        private Transform[] _shards;
        private SpriteRenderer[] _shardSrs;
        private Vector2[] _dirs;
        private float _radius;
        private float _elapsed;
        private const float Duration = 0.38f;

        public void Init(float radius, Sprite ringSp, Sprite shardSp, Sprite dotSp)
        {
            _radius = Mathf.Max(0.7f, radius);

            GameObject ringGo = new GameObject("ToxicRing");
            ringGo.transform.SetParent(transform, false);
            _ringSr = ringGo.AddComponent<SpriteRenderer>();
            _ringSr.sprite = ringSp;
            _ringSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _ringSr.sortingLayerName = "Props_Low";
            _ringSr.sortingOrder = 12;
            _ringSr.color = new Color(0.66f, 0.96f, 0.44f, 0.92f);

            const int count = 8;
            _shards = new Transform[count];
            _shardSrs = new SpriteRenderer[count];
            _dirs = new Vector2[count];

            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + 0.2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                _dirs[i] = dir;

                GameObject sh = new GameObject($"Shard_{i}");
                sh.transform.SetParent(transform, false);
                sh.transform.rotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                SpriteRenderer sr = sh.AddComponent<SpriteRenderer>();
                bool isPurpleSpike = (i % 2 == 0);
                sr.sprite = isPurpleSpike ? shardSp : dotSp;
                sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 10;
                sr.color = isPurpleSpike
                    ? new Color(0.76f, 0.42f, 1.0f, 1f)
                    : new Color(0.55f, 0.96f, 0.42f, 1f);
                sh.transform.localScale = isPurpleSpike ? new Vector3(0.72f, 0.72f, 1f) : new Vector3(0.85f, 0.85f, 1f);

                _shards[i] = sh.transform;
                _shardSrs[i] = sr;
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            float ease = 1f - (1f - t) * (1f - t);

            if (_ringSr != null)
            {
                float d = Mathf.Lerp(0.45f, _radius * 2.15f, ease);
                _ringSr.transform.localScale = new Vector3(d, d * 0.82f, 1f);
                Color c = Color.Lerp(new Color(0.72f, 1.0f, 0.56f, 1f), new Color(0.68f, 0.34f, 0.96f, 1f), t);
                c.a = Mathf.Clamp01(1f - t * t);
                _ringSr.color = c;
            }

            for (int i = 0; i < _shards.Length; i++)
            {
                if (_shards[i] == null) continue;
                float dist = Mathf.Lerp(0.15f, _radius * 1.05f, ease);
                float arcY = Mathf.Sin(t * Mathf.PI) * 0.28f;
                _shards[i].localPosition = new Vector3(_dirs[i].x * dist, _dirs[i].y * dist * 0.82f + arcY, 0f);
                Color sc = _shardSrs[i].color;
                sc.a = Mathf.Clamp01(1f - t * 1.1f);
                _shardSrs[i].color = sc;
            }

            if (_elapsed >= Duration) Destroy(gameObject);
        }
    }

    internal sealed class WolfClawVfxRunner : MonoBehaviour
    {
        private SpriteRenderer _arcSr;
        private Transform[] _sparks;
        private SpriteRenderer[] _sparkSrs;
        private Vector2[] _vels;
        private float _reach;
        private float _elapsed;
        private const float Duration = 0.26f;

        public void Init(Vector2 dir, float reach, Sprite clawSp, Sprite dotSp)
        {
            _reach = Mathf.Max(0.8f, reach);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang);

            GameObject arcGo = new GameObject("ClawArc");
            arcGo.transform.SetParent(transform, false);
            _arcSr = arcGo.AddComponent<SpriteRenderer>();
            _arcSr.sprite = clawSp;
            _arcSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _arcSr.sortingLayerName = "AtmosphereFX";
            _arcSr.sortingOrder = 11;
            _arcSr.color = new Color(0.95f, 0.52f, 1.0f, 1f);
            float s = _reach * 0.95f;
            arcGo.transform.localScale = new Vector3(s, s, 1f);

            const int count = 6;
            _sparks = new Transform[count];
            _sparkSrs = new SpriteRenderer[count];
            _vels = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                GameObject spGo = new GameObject($"Spark_{i}");
                spGo.transform.SetParent(transform, false);
                SpriteRenderer sr = spGo.AddComponent<SpriteRenderer>();
                sr.sprite = dotSp;
                sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 12;
                sr.color = (i % 2 == 0) ? new Color(1f, 0.85f, 1f, 1f) : new Color(0.96f, 0.30f, 0.56f, 1f);
                spGo.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

                _sparks[i] = spGo.transform;
                _sparkSrs[i] = sr;
                _vels[i] = new Vector2(Random.Range(1.2f, 2.8f), Random.Range(-1.4f, 1.4f));
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);

            if (_arcSr != null)
            {
                float s = Mathf.Lerp(_reach * 0.72f, _reach * 1.18f, 1f - (1f - t) * (1f - t));
                _arcSr.transform.localScale = new Vector3(s, s, 1f);
                _arcSr.transform.localPosition = new Vector3(t * 0.25f, 0f, 0f);
                Color c = Color.Lerp(new Color(1f, 0.88f, 1f, 1f), new Color(0.84f, 0.24f, 0.72f, 1f), t);
                c.a = Mathf.Clamp01(1f - t * t);
                _arcSr.color = c;
            }

            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i] == null) continue;
                _sparks[i].localPosition += (Vector3)(_vels[i] * Time.deltaTime);
                Color sc = _sparkSrs[i].color;
                sc.a = Mathf.Clamp01(1f - t);
                _sparkSrs[i].color = sc;
            }

            if (_elapsed >= Duration) Destroy(gameObject);
        }
    }

    internal sealed class BossShockwaveVfxRunner : MonoBehaviour
    {
        private SpriteRenderer _outerRingSr;
        private SpriteRenderer _innerRingSr;
        private Transform[] _debris;
        private SpriteRenderer[] _debrisSrs;
        private Vector2[] _dirs;
        private float _radius;
        private float _elapsed;
        private const float Duration = 0.56f;

        public void Init(float radius, Sprite ringSp, Sprite shardSp, Sprite dotSp)
        {
            _radius = Mathf.Max(1.4f, radius);

            GameObject outerGo = new GameObject("OuterRuneWave");
            outerGo.transform.SetParent(transform, false);
            _outerRingSr = outerGo.AddComponent<SpriteRenderer>();
            _outerRingSr.sprite = ringSp;
            _outerRingSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _outerRingSr.sortingLayerName = "Props_Low";
            _outerRingSr.sortingOrder = 13;

            GameObject innerGo = new GameObject("InnerCyanWave");
            innerGo.transform.SetParent(transform, false);
            _innerRingSr = innerGo.AddComponent<SpriteRenderer>();
            _innerRingSr.sprite = ringSp;
            _innerRingSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _innerRingSr.sortingLayerName = "Props_Low";
            _innerRingSr.sortingOrder = 14;

            const int count = 12;
            _debris = new Transform[count];
            _debrisSrs = new SpriteRenderer[count];
            _dirs = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f;
                _dirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));

                GameObject dGo = new GameObject($"RuneShard_{i}");
                dGo.transform.SetParent(transform, false);
                dGo.transform.rotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                SpriteRenderer sr = dGo.AddComponent<SpriteRenderer>();
                bool isCyan = (i % 2 == 0);
                sr.sprite = isCyan ? shardSp : dotSp;
                sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 11;
                sr.color = isCyan ? new Color(0.45f, 0.96f, 1.0f, 1f) : new Color(0.84f, 0.45f, 1.0f, 1f);
                dGo.transform.localScale = isCyan ? new Vector3(1.05f, 1.05f, 1f) : new Vector3(1.1f, 1.1f, 1f);

                _debris[i] = dGo.transform;
                _debrisSrs[i] = sr;
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            if (_outerRingSr != null)
            {
                float d = Mathf.Lerp(0.8f, _radius * 2.25f, ease);
                _outerRingSr.transform.localScale = new Vector3(d, d * 0.82f, 1f);
                Color c = Color.Lerp(new Color(0.95f, 0.98f, 1f, 1f), new Color(0.68f, 0.28f, 0.98f, 1f), t);
                c.a = Mathf.Clamp01(1f - t * t);
                _outerRingSr.color = c;
            }

            if (_innerRingSr != null)
            {
                float d2 = Mathf.Lerp(0.4f, _radius * 1.65f, ease);
                _innerRingSr.transform.localScale = new Vector3(d2, d2 * 0.82f, 1f);
                _innerRingSr.transform.Rotate(0f, 0f, -95f * Time.deltaTime);
                Color c2 = new Color(0.42f, 0.96f, 1f, Mathf.Clamp01(1f - t * 1.15f));
                _innerRingSr.color = c2;
            }

            for (int i = 0; i < _debris.Length; i++)
            {
                if (_debris[i] == null) continue;
                float dist = Mathf.Lerp(0.3f, _radius * 1.12f, ease);
                float lift = Mathf.Sin(t * Mathf.PI) * 0.42f;
                _debris[i].localPosition = new Vector3(_dirs[i].x * dist, _dirs[i].y * dist * 0.82f + lift, 0f);
                Color dc = _debrisSrs[i].color;
                dc.a = Mathf.Clamp01(1f - t * 1.05f);
                _debrisSrs[i].color = dc;
            }

            if (_elapsed >= Duration) Destroy(gameObject);
        }
    }

    internal sealed class BossCleaveVfxRunner : MonoBehaviour
    {
        private SpriteRenderer _waveSr;
        private Transform[] _shards;
        private SpriteRenderer[] _shardSrs;
        private Vector2[] _vels;
        private float _length;
        private float _width;
        private float _elapsed;
        private const float Duration = 0.34f;

        public void Init(Vector2 dir, float length, float width, Sprite clawSp, Sprite shardSp, Sprite dotSp)
        {
            _length = Mathf.Max(1.2f, length);
            _width = Mathf.Max(1.0f, width);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang);

            GameObject waveGo = new GameObject("ArcaneWave");
            waveGo.transform.SetParent(transform, false);
            _waveSr = waveGo.AddComponent<SpriteRenderer>();
            _waveSr.sprite = clawSp;
            _waveSr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            _waveSr.sortingLayerName = "AtmosphereFX";
            _waveSr.sortingOrder = 11;
            _waveSr.color = new Color(0.46f, 0.96f, 1f, 1f);

            const int count = 8;
            _shards = new Transform[count];
            _shardSrs = new SpriteRenderer[count];
            _vels = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                GameObject sGo = new GameObject($"RuneSpark_{i}");
                sGo.transform.SetParent(transform, false);
                SpriteRenderer sr = sGo.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 2 == 0) ? shardSp : dotSp;
                sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 12;
                sr.color = (i % 2 == 0) ? new Color(0.55f, 0.98f, 1f, 1f) : new Color(0.86f, 0.44f, 1f, 1f);
                sGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

                _shards[i] = sGo.transform;
                _shardSrs[i] = sr;
                _vels[i] = new Vector2(Random.Range(1.8f, 3.8f), Random.Range(-1.8f, 1.8f));
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            float ease = 1f - (1f - t) * (1f - t);

            if (_waveSr != null)
            {
                _waveSr.transform.localScale = new Vector3(_length * Mathf.Lerp(0.65f, 1.15f, ease), _width * 1.12f, 1f);
                _waveSr.transform.localPosition = new Vector3(Mathf.Lerp(-0.25f, 0.45f, ease), 0f, 0f);
                Color c = Color.Lerp(new Color(0.92f, 1f, 1f, 1f), new Color(0.66f, 0.34f, 0.98f, 1f), t);
                c.a = Mathf.Clamp01(1f - t * t);
                _waveSr.color = c;
            }

            for (int i = 0; i < _shards.Length; i++)
            {
                if (_shards[i] == null) continue;
                _shards[i].localPosition += (Vector3)(_vels[i] * Time.deltaTime);
                Color sc = _shardSrs[i].color;
                sc.a = Mathf.Clamp01(1f - t);
                _shardSrs[i].color = sc;
            }

            if (_elapsed >= Duration) Destroy(gameObject);
        }
    }
}
