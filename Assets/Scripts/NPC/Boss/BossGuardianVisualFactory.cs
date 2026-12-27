using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems.Boss
{
    /// <summary>
    /// Generates crisp 64-PPU pixel-art placeholder silhouettes for every Multi-Part slot
    /// of Map 1D's Boss Guardian (~3x player height) when BossGuardianConfig sprite slots are left null.
    /// Zero allocations after first cache warm-up; all textures use FilterMode.Point.
    /// </summary>
    public static class BossGuardianVisualFactory
    {
        private static Sprite _bodyPhase1;
        private static Sprite _bodyPhase2;
        private static Sprite _cloak;
        private static Sprite _towerShield;
        private static Sprite _halberd;
        private static Sprite _scythe;
        private static Sprite _tendrilOverlay;
        private static Sprite _groundShadow;

        private static readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private static readonly List<Sprite> _ownedSprites = new List<Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _bodyPhase1 = null;
            _bodyPhase2 = null;
            _cloak = null;
            _towerShield = null;
            _halberd = null;
            _scythe = null;
            _tendrilOverlay = null;
            _groundShadow = null;
            _ownedTextures.Clear();
            _ownedSprites.Clear();
        }

        public static Sprite GetBodyPhase1(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.bodyPhase1Sprite != null) return cfg.bodyPhase1Sprite;
            if (_bodyPhase1 == null) _bodyPhase1 = BuildSentinelBodySprite(phase2: false);
            return _bodyPhase1;
        }

        public static Sprite GetBodyPhase2(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.bodyPhase2Sprite != null) return cfg.bodyPhase2Sprite;
            if (_bodyPhase2 == null) _bodyPhase2 = BuildSentinelBodySprite(phase2: true);
            return _bodyPhase2;
        }

        public static Sprite GetCloak(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.cloakSprite != null) return cfg.cloakSprite;
            if (_cloak == null) _cloak = BuildCloakSprite();
            return _cloak;
        }

        public static Sprite GetTowerShield(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.towerShieldSprite != null) return cfg.towerShieldSprite;
            if (_towerShield == null) _towerShield = BuildTowerShieldSprite();
            return _towerShield;
        }

        public static Sprite GetHalberd(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.halberdSprite != null) return cfg.halberdSprite;
            if (_halberd == null) _halberd = BuildHalberdSprite();
            return _halberd;
        }

        public static Sprite GetScythe(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.scytheSprite != null) return cfg.scytheSprite;
            if (_scythe == null) _scythe = BuildScytheSprite();
            return _scythe;
        }

        public static Sprite GetTendrilOverlay(BossGuardianConfig cfg)
        {
            if (cfg != null && cfg.tendrilOverlaySprite != null) return cfg.tendrilOverlaySprite;
            if (_tendrilOverlay == null) _tendrilOverlay = BuildTendrilOverlaySprite();
            return _tendrilOverlay;
        }

        public static Sprite GetGroundShadow()
        {
            if (_groundShadow == null) _groundShadow = BuildGroundShadowSprite();
            return _groundShadow;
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

        private static void FillRect(Color[] buf, int w, int h, int x0, int y0, int rw, int rh, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y0 + rh); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x0 + rw); x++)
                    buf[y * w + x] = c;
        }

        private static void FillEllipse(Color[] buf, int w, int h, float cx, float cy, float rx, float ry, Color c)
        {
            int xMin = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1));
            int xMax = Mathf.Min(w - 1, Mathf.CeilToInt(cx + rx + 1));
            int yMin = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1));
            int yMax = Mathf.Min(h - 1, Mathf.CeilToInt(cy + ry + 1));
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    if (nx * nx + ny * ny <= 1f) buf[y * w + x] = c;
                }
            }
        }

        private static void ApplyOutline(Color[] buf, int w, int h, Color ink)
        {
            Color[] copy = (Color[])buf.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    if (copy[y * w + x].a > 0.1f) continue;
                    bool neighbor =
                        copy[(y - 1) * w + x].a > 0.5f ||
                        copy[(y + 1) * w + x].a > 0.5f ||
                        copy[y * w + (x - 1)].a > 0.5f ||
                        copy[y * w + (x + 1)].a > 0.5f;
                    if (neighbor) buf[y * w + x] = ink;
                }
            }
        }

        private static Sprite BuildSentinelBodySprite(bool phase2)
        {
            // 128x160 @ 64 PPU = 2.0u wide x 2.5u tall (~3x Aren's visual silhouette)
            const int w = 128;
            const int h = 160;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];

            Color ink = new Color(0.08f, 0.06f, 0.12f, 1f);
            Color steelDark = phase2 ? new Color(0.18f, 0.14f, 0.25f, 1f) : new Color(0.22f, 0.22f, 0.30f, 1f);
            Color steelMid = phase2 ? new Color(0.28f, 0.21f, 0.36f, 1f) : new Color(0.35f, 0.36f, 0.46f, 1f);
            Color steelHi = phase2 ? new Color(0.46f, 0.36f, 0.58f, 1f) : new Color(0.56f, 0.58f, 0.70f, 1f);
            Color goldTrim = phase2 ? new Color(0.84f, 0.52f, 0.72f, 1f) : new Color(0.82f, 0.68f, 0.38f, 1f);
            Color coreGlow = phase2 ? new Color(1.0f, 0.24f, 0.58f, 1f) : new Color(0.56f, 0.88f, 1.0f, 1f);
            Color coreHot = phase2 ? new Color(1.0f, 0.84f, 0.94f, 1f) : new Color(0.92f, 0.98f, 1.0f, 1f);
            Color clothDark = phase2 ? new Color(0.24f, 0.08f, 0.26f, 1f) : new Color(0.24f, 0.14f, 0.28f, 1f);

            // Armored greaves & boots (y: 12..54)
            FillRect(buf, w, h, 36, 12, 20, 42, steelDark);
            FillRect(buf, w, h, 72, 12, 20, 42, steelDark);
            FillRect(buf, w, h, 40, 18, 12, 34, steelMid);
            FillRect(buf, w, h, 76, 18, 12, 34, steelMid);
            FillRect(buf, w, h, 42, 30, 8, 12, steelHi); // knee plates
            FillRect(buf, w, h, 78, 30, 8, 12, steelHi);
            FillRect(buf, w, h, 34, 12, 24, 9, steelMid); // armored sabatons
            FillRect(buf, w, h, 70, 12, 24, 9, steelMid);

            // Waist tabard & armored tassets (y: 44..72)
            FillRect(buf, w, h, 48, 38, 32, 34, clothDark);
            FillRect(buf, w, h, 50, 38, 28, 4, goldTrim);
            FillRect(buf, w, h, 34, 48, 18, 24, steelMid);
            FillRect(buf, w, h, 76, 48, 18, 24, steelMid);
            FillRect(buf, w, h, 36, 66, 56, 7, goldTrim); // belt

            // Broad sentinel cuirass / chestplate (y: 72..120)
            for (int y = 72; y < 120; y++)
            {
                float ny = (y - 72) / 48f;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(26f, 36f, ny));
                for (int x = 64 - halfW; x <= 64 + halfW; x++)
                {
                    float nx = Mathf.Abs(x - 64) / (float)Mathf.Max(1, halfW);
                    buf[y * w + x] = nx < 0.35f ? steelHi : (nx < 0.72f ? steelMid : steelDark);
                }
            }
            // Gold gorget & chest trim
            FillRect(buf, w, h, 40, 114, 48, 6, goldTrim);
            FillRect(buf, w, h, 46, 73, 36, 4, goldTrim);

            // Glowing chest rune core (cracked & blazing in Phase 2)
            FillEllipse(buf, w, h, 64f, 95f, phase2 ? 12f : 8f, phase2 ? 14f : 10f, coreGlow);
            FillEllipse(buf, w, h, 64f, 95f, phase2 ? 6f : 4f, phase2 ? 8f : 5f, coreHot);
            if (phase2)
            {
                // Jagged crimson void fractures spreading across torso
                for (int i = -18; i <= 18; i++)
                {
                    int fy1 = Mathf.Clamp(95 + i / 2 + (int)(Mathf.Sin(i * 0.5f) * 3f), 74, 118);
                    int fy2 = Mathf.Clamp(95 - i / 2 + (int)(Mathf.Cos(i * 0.5f) * 3f), 74, 118);
                    buf[fy1 * w + (64 + i)] = coreGlow;
                    buf[fy2 * w + (64 + i)] = coreGlow;
                }
            }

            // Massive horned pauldrons (left & right shoulders)
            FillEllipse(buf, w, h, 26f, 110f, 18f, 15f, steelDark);
            FillEllipse(buf, w, h, 27f, 113f, 14f, 11f, steelMid);
            FillEllipse(buf, w, h, 29f, 116f, 8f, 6f, steelHi);
            FillEllipse(buf, w, h, 102f, 110f, 18f, 15f, steelDark);
            FillEllipse(buf, w, h, 101f, 113f, 14f, 11f, steelMid);
            FillEllipse(buf, w, h, 99f, 116f, 8f, 6f, steelHi);

            // Armored gauntlets / arms
            FillRect(buf, w, h, 14, 72, 18, 32, steelDark);
            FillRect(buf, w, h, 17, 74, 11, 26, steelMid);
            FillRect(buf, w, h, 96, 72, 18, 32, steelDark);
            FillRect(buf, w, h, 100, 74, 11, 26, steelMid);

            // Crowned Greathelm (y: 118..148)
            FillEllipse(buf, w, h, 64f, 132f, 16f, 16f, steelDark);
            FillEllipse(buf, w, h, 64f, 134f, 12f, 13f, steelMid);
            FillRect(buf, w, h, 61, 122, 6, 26, goldTrim); // helm crest
            // Crown horns
            for (int i = 0; i < 14; i++)
            {
                FillRect(buf, w, h, 46 - i / 2, 140 + i, 4, 2, goldTrim);
                FillRect(buf, w, h, 78 + i / 2, 140 + i, 4, 2, goldTrim);
            }
            // Visor slit & blazing eyes
            FillRect(buf, w, h, 52, 128, 24, 6, ink);
            FillRect(buf, w, h, 55, 130, 6, 3, coreGlow);
            FillRect(buf, w, h, 67, 130, 6, 3, coreGlow);
            FillRect(buf, w, h, 57, 131, 3, 2, coreHot);
            FillRect(buf, w, h, 68, 131, 3, 2, coreHot);

            ApplyOutline(buf, w, h, ink);
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.5f, 0.08f), 64f);
        }

        private static Sprite BuildCloakSprite()
        {
            const int w = 128;
            const int h = 152;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];
            Color ink = new Color(0.08f, 0.05f, 0.12f, 1f);
            Color cloakDark = new Color(0.18f, 0.09f, 0.24f, 1f);
            Color cloakMid = new Color(0.30f, 0.14f, 0.36f, 1f);
            Color cloakHi = new Color(0.46f, 0.22f, 0.48f, 1f);
            Color trim = new Color(0.78f, 0.62f, 0.36f, 1f);

            for (int y = 14; y < 126; y++)
            {
                float ny = (y - 14) / 112f;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(48f, 34f, ny));
                for (int x = 64 - halfW; x <= 64 + halfW; x++)
                {
                    // Tattered ragged hem at bottom
                    int hemCut = 14 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(x * 0.24f)) * 9f);
                    if (y < hemCut) continue;

                    float fold = Mathf.Sin((x - 64) * 0.18f);
                    Color c = fold > 0.35f ? cloakHi : (fold > -0.35f ? cloakMid : cloakDark);
                    if (y <= hemCut + 3 && y >= hemCut) c = trim;
                    buf[y * w + x] = c;
                }
            }

            ApplyOutline(buf, w, h, ink);
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.5f, 0.08f), 64f);
        }

        private static Sprite BuildTowerShieldSprite()
        {
            const int w = 64;
            const int h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];
            Color ink = new Color(0.08f, 0.06f, 0.12f, 1f);
            Color ironDark = new Color(0.20f, 0.22f, 0.30f, 1f);
            Color ironMid = new Color(0.34f, 0.36f, 0.48f, 1f);
            Color ironHi = new Color(0.54f, 0.58f, 0.72f, 1f);
            Color gold = new Color(0.86f, 0.70f, 0.38f, 1f);
            Color ward = new Color(0.62f, 0.88f, 1.0f, 1f);

            for (int y = 8; y < 88; y++)
            {
                float ny = (y - 8) / 80f;
                float halfW = ny < 0.25f ? Mathf.Lerp(4f, 22f, ny / 0.25f) : Mathf.Lerp(22f, 25f, (ny - 0.25f) / 0.75f);
                int hw = Mathf.RoundToInt(halfW);
                for (int x = 32 - hw; x <= 32 + hw; x++)
                {
                    bool border = x <= 32 - hw + 3 || x >= 32 + hw - 3 || y >= 84 || y <= 11;
                    if (border)
                    {
                        buf[y * w + x] = gold;
                    }
                    else
                    {
                        float nx = Mathf.Abs(x - 32) / Mathf.Max(1f, halfW);
                        buf[y * w + x] = nx < 0.25f ? ironHi : (nx < 0.65f ? ironMid : ironDark);
                    }
                }
            }
            // Central vertical rib & arcane ward diamond
            FillRect(buf, w, h, 30, 14, 4, 68, gold);
            FillEllipse(buf, w, h, 32f, 52f, 8f, 11f, ward);
            FillEllipse(buf, w, h, 32f, 52f, 4f, 6f, Color.white);

            ApplyOutline(buf, w, h, ink);
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite BuildHalberdSprite()
        {
            const int w = 48;
            const int h = 144;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];
            Color ink = new Color(0.08f, 0.06f, 0.12f, 1f);
            Color shaft = new Color(0.32f, 0.24f, 0.22f, 1f);
            Color shaftHi = new Color(0.50f, 0.38f, 0.32f, 1f);
            Color bladeMid = new Color(0.68f, 0.72f, 0.84f, 1f);
            Color bladeEdge = new Color(0.95f, 0.98f, 1.0f, 1f);
            Color gold = new Color(0.86f, 0.70f, 0.38f, 1f);
            Color rune = new Color(0.60f, 0.90f, 1.0f, 1f);

            // Long iron-bound polearm shaft
            FillRect(buf, w, h, 21, 8, 6, 116, shaft);
            FillRect(buf, w, h, 22, 8, 2, 116, shaftHi);
            FillRect(buf, w, h, 19, 8, 10, 6, gold); // pommel cap
            FillRect(buf, w, h, 19, 96, 10, 7, gold); // collar

            // Spear tip (y: 118..140)
            for (int y = 118; y < 140; y++)
            {
                int hw = Mathf.RoundToInt(Mathf.Lerp(6f, 0.5f, (y - 118) / 22f));
                for (int x = 24 - hw; x <= 24 + hw; x++)
                    buf[y * w + x] = Mathf.Abs(x - 24) >= hw - 1 ? bladeEdge : bladeMid;
            }

            // Broad crescent axe blade on +X side (y: 94..128)
            for (int y = 94; y <= 128; y++)
            {
                float ny = (y - 111f) / 17f;
                int reach = Mathf.RoundToInt(18f * Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny)));
                for (int x = 27; x <= 27 + reach && x < w - 1; x++)
                {
                    bool edge = x >= 27 + reach - 2;
                    buf[y * w + x] = edge ? bladeEdge : bladeMid;
                }
            }
            // Back spike on -X side
            for (int y = 107; y <= 115; y++)
            {
                int spikeLen = 11 - Mathf.Abs(y - 111) * 2;
                for (int x = 21 - spikeLen; x < 21; x++)
                    buf[y * w + x] = bladeMid;
            }
            FillEllipse(buf, w, h, 24f, 108f, 3.5f, 3.5f, rune);

            ApplyOutline(buf, w, h, ink);
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.5f, 0.22f), 64f);
        }

        private static Sprite BuildScytheSprite()
        {
            const int w = 80;
            const int h = 152;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];
            Color ink = new Color(0.08f, 0.04f, 0.14f, 1f);
            Color voidShaft = new Color(0.20f, 0.12f, 0.28f, 1f);
            Color voidCore = new Color(0.95f, 0.24f, 0.58f, 1f);
            Color bladeDark = new Color(0.32f, 0.14f, 0.42f, 1f);
            Color bladeGlow = new Color(1.0f, 0.34f, 0.66f, 1f);
            Color bladeHot = new Color(1.0f, 0.90f, 0.96f, 1f);

            // Jagged void staff
            FillRect(buf, w, h, 27, 8, 7, 128, voidShaft);
            FillRect(buf, w, h, 29, 14, 2, 114, voidCore);

            // Sweeping giant crimson-violet scythe blade curving right and down
            for (int y = 84; y < 146; y++)
            {
                for (int x = 26; x < w - 2; x++)
                {
                    float dx = (x - 42f) / 34f;
                    float dy = (y - 104f) / 38f;
                    float dOut = Mathf.Sqrt(dx * dx + dy * dy);
                    float idx = (x - 46f) / 28f;
                    float idy = (y - 95f) / 32f;
                    float dIn = Mathf.Sqrt(idx * idx + idy * idy);

                    if (dOut <= 1.0f && dIn >= 0.78f && y >= 94)
                    {
                        bool hotEdge = dIn <= 0.88f || dOut >= 0.92f;
                        buf[y * w + x] = hotEdge ? bladeHot : (dOut > 0.78f ? bladeGlow : bladeDark);
                    }
                }
            }
            FillEllipse(buf, w, h, 31f, 132f, 6f, 6f, bladeGlow);
            FillEllipse(buf, w, h, 31f, 132f, 3f, 3f, bladeHot);

            ApplyOutline(buf, w, h, ink);
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.38f, 0.22f), 64f);
        }

        private static Sprite BuildTendrilOverlaySprite()
        {
            const int w = 64;
            const int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];
            float cx = (w - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float sway = Mathf.Sin(ny * Mathf.PI * 2.2f) * 11f * (0.2f + ny * 0.8f);
                float halfW = Mathf.Lerp(10f, 1.5f, ny);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x - cx) - sway);
                    if (dx <= halfW)
                    {
                        float e = dx / Mathf.Max(1f, halfW);
                        buf[y * w + x] = e > 0.72f
                            ? new Color(0.08f, 0.04f, 0.14f, 0.95f)
                            : (e < 0.26f ? new Color(1f, 0.30f, 0.64f, 0.92f) : new Color(0.28f, 0.10f, 0.38f, 0.92f));
                    }
                }
            }
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.5f, 0.08f), 64f);
        }

        private static Sprite BuildGroundShadowSprite()
        {
            const int w = 96;
            const int h = 48;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] buf = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / (cx - 2f);
                    float ny = (y - cy) / (cy - 2f);
                    float d = nx * nx + ny * ny;
                    if (d <= 1f)
                    {
                        float a = Mathf.Lerp(0.54f, 0f, d * d);
                        buf[y * w + x] = new Color(0.04f, 0.02f, 0.08f, a);
                    }
                }
            }
            tex.SetPixels(buf);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f), 42f);
        }
    }
}
