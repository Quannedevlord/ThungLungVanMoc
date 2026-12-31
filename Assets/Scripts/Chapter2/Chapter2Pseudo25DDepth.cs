using UnityEngine;

namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Fake 2.5D Forest Depth &amp; Screen-Edge Parallax Controller for Chapter 2 ("Rừng Thì Thầm").
    /// Enhances visual depth WITHOUT redrawing characters or breaking 64 PPU pixel-perfect rendering:
    /// - Foreground overhanging parallax canopy boughs tucked gracefully along the viewport corners (1.16x parallax)
    ///   with subtle breeze sway so the screen feels framed inside a towering deep woodland canopy.
    /// - Smooth, airy volumetric diagonal canopy light shafts (procedural anti-aliased bilinear gradient, low alpha)
    ///   drifting gently across clearings without ever washing out crisp pixel art underneath.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Chapter2Pseudo25DDepth : MonoBehaviour
    {
        [Header("Sprites (64 PPU Boughs + Optional Shaft)")]
        [SerializeField] private Sprite leftBoughSprite;
        [SerializeField] private Sprite rightBoughSprite;
        [SerializeField] private Sprite lightShaftSprite;

        [Header("Parallax & Framing Tuning")]
        [SerializeField] private float foregroundParallaxStrength = 0.16f;
        [SerializeField, Range(0.2f, 0.90f)] private float boughBaseAlpha = 0.78f;
        [SerializeField] private Vector3[] lightShaftWorldPositions;

        private Camera _cam;
        private Vector3 _originCamPos;
        private bool _hasOrigin;

        private readonly Transform[] _cornerBoughs = new Transform[4];
        private readonly SpriteRenderer[] _cornerRenderers = new SpriteRenderer[4];
        private readonly Vector2[] _cornerOffsets =
        {
            new Vector2(-0.84f,  0.84f), // Top-Left overhanging foreground bough
            new Vector2( 0.84f,  0.84f), // Top-Right overhanging foreground bough
            new Vector2(-0.88f, -0.84f), // Bottom-Left foreground woodland fringe
            new Vector2( 0.88f, -0.84f)  // Bottom-Right foreground woodland fringe
        };

        private Transform[] _shaftTransforms;
        private SpriteRenderer[] _shaftRenderers;
        private Vector3[] _shaftBasePos;
        private float[] _shaftPhase;
        private Texture2D _smoothShaftTex;
        private Sprite _smoothShaftSprite;
        private bool _isPurified;

        public void Configure(Sprite leftBough, Sprite rightBough, Sprite shaft, Vector3[] shaftPositions)
        {
            leftBoughSprite = leftBough;
            rightBoughSprite = rightBough;
            lightShaftSprite = shaft;
            lightShaftWorldPositions = shaftPositions;
        }

        public void SetPurifiedSunlight(bool purified)
        {
            _isPurified = purified;
            ApplyCornerBoughTint();
            if (_shaftTransforms != null)
            {
                for (int i = 0; i < _shaftTransforms.Length; i++)
                {
                    if (_shaftTransforms[i] == null) continue;
                    float sx = (1.85f + (i % 3) * 0.32f) * (_isPurified ? 1.38f : 1.0f);
                    float sy = (2.35f + (i % 2) * 0.35f) * (_isPurified ? 1.35f : 1.0f);
                    _shaftTransforms[i].localScale = new Vector3(sx, sy, 1f);
                }
            }
        }

        public void SetCornerBoughsAlphaMultiplier(float alphaMult)
        {
            float clamped = Mathf.Clamp01(alphaMult);
            for (int i = 0; i < _cornerBoughs.Length; i++)
            {
                if (_cornerBoughs[i] == null) continue;
                bool show = clamped > 0.005f;
                if (_cornerBoughs[i].gameObject.activeSelf != show)
                    _cornerBoughs[i].gameObject.SetActive(show);
                if (show && _cornerRenderers[i] != null)
                {
                    Color c = _cornerRenderers[i].color;
                    c.a = (i < 2 ? boughBaseAlpha : boughBaseAlpha * 0.62f) * clamped;
                    _cornerRenderers[i].color = c;
                }
            }
        }

        private void ApplyCornerBoughTint()
        {
            // When Chapter 2 is purified & sunlit, remove all 4 dark corner foliage silhouettes
            // so the bright forest screen stays crystal clear with zero dark edge blotches!
            if (_isPurified)
            {
                SetCornerBoughsAlphaMultiplier(0f);
                return;
            }

            Color target = new Color(0.32f, 0.54f, 0.52f, boughBaseAlpha);
            for (int i = 0; i < _cornerBoughs.Length; i++)
            {
                if (_cornerBoughs[i] != null && !_cornerBoughs[i].gameObject.activeSelf)
                    _cornerBoughs[i].gameObject.SetActive(true);
                if (_cornerRenderers[i] != null)
                    _cornerRenderers[i].color = target;
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            _cam = Camera.main;
            _isPurified |= ThungLungVanMoc.Player.PlayerProgressState.HasInstance
                && ThungLungVanMoc.Player.PlayerProgressState.Instance.IsBossDefeated(Chapter2Constants.Map2DBossId);
            BuildForegroundCornerBoughs();
            BuildVolumetricLightShafts();
            if (_isPurified) SetPurifiedSunlight(true);
        }

        private void OnDestroy()
        {
            if (_smoothShaftSprite != null) Destroy(_smoothShaftSprite);
            if (_smoothShaftTex != null) Destroy(_smoothShaftTex);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 camPos = _cam.transform.position;
            if (!_hasOrigin)
            {
                _originCamPos = camPos;
                _hasOrigin = true;
            }

            float orthoH = _cam.orthographicSize;
            float orthoW = orthoH * _cam.aspect;
            Vector2 camDelta = (Vector2)(camPos - _originCamPos);
            float t = Time.time;

            // 1. Update foreground overhanging parallax canopy boughs framing outer viewport corners (corrupted twilight only)
            if (!_isPurified)
            {
                for (int i = 0; i < 4; i++)
                {
                    Transform bough = _cornerBoughs[i];
                    if (bough == null || !bough.gameObject.activeSelf) continue;

                    // Subtle smooth parallax wave so near-plane boughs shift faster than ground without drifting off-screen
                    float px = -Mathf.Sin(camDelta.x * foregroundParallaxStrength + i * 1.15f) * 0.42f;
                    float py = -Mathf.Sin(camDelta.y * foregroundParallaxStrength + i * 0.90f) * 0.24f;
                    float breezeX = Mathf.Sin(t * 1.05f + i * 1.7f) * 0.08f;
                    float breezeRot = Mathf.Sin(t * 0.88f + i * 2.1f) * 1.9f;

                    Vector3 worldPos = new Vector3(
                        camPos.x + _cornerOffsets[i].x * orthoW + px + breezeX,
                        camPos.y + _cornerOffsets[i].y * orthoH + py,
                        0f);
                    bough.position = worldPos;
                    bough.localRotation = Quaternion.Euler(0f, 0f, (i >= 2 ? (i == 2 ? 16f : -16f) : 0f) + breezeRot);

                    if (_cornerRenderers[i] != null)
                    {
                        Color c = _cornerRenderers[i].color;
                        c.a = (i < 2 ? boughBaseAlpha : boughBaseAlpha * 0.62f);
                        _cornerRenderers[i].color = c;
                    }
                }
            }

            // 2. Gently animate silky low-alpha volumetric canopy god-rays drifting diagonally through clearings
            if (_shaftTransforms != null)
            {
                for (int i = 0; i < _shaftTransforms.Length; i++)
                {
                    if (_shaftTransforms[i] == null || _shaftRenderers[i] == null) continue;
                    float p = _shaftPhase[i];
                    float drift = Mathf.Sin(t * 0.36f + p) * 0.38f;
                    _shaftTransforms[i].position = _shaftBasePos[i] + new Vector3(drift, 0f, 0f);
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 0.68f + p * 1.4f);
                    _shaftRenderers[i].color = _isPurified
                        ? new Color(1.00f, 0.96f, 0.74f, 0.24f + 0.14f * pulse)
                        : new Color(0.68f, 0.98f, 0.86f, 0.055f + 0.055f * pulse);
                }
            }
        }

        private void BuildForegroundCornerBoughs()
        {
            if (leftBoughSprite == null && rightBoughSprite == null) return;
            Shader unlit = Shader.Find("Sprites/Default");
            Material mat = unlit != null ? new Material(unlit) : null;

            for (int i = 0; i < 4; i++)
            {
                bool isLeft = (i % 2 == 0);
                Sprite sp = isLeft ? (leftBoughSprite ?? rightBoughSprite) : (rightBoughSprite ?? leftBoughSprite);
                if (sp == null) continue;

                GameObject go = new GameObject($"FG_ParallaxCanopyBough_{i}");
                go.transform.SetParent(transform, false);
                float scale = (i < 2) ? 1.38f : 1.08f;
                go.transform.localScale = new Vector3(scale, (i < 2 ? scale : -scale), 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                if (mat != null) sr.sharedMaterial = mat;
                // Deep twilight woodland silhouette tint so foreground foliage creates clear 2.5D depth separation
                sr.color = new Color(0.32f, 0.54f, 0.52f, boughBaseAlpha);
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 15;

                _cornerBoughs[i] = go.transform;
                _cornerRenderers[i] = sr;
            }
        }

        private void BuildVolumetricLightShafts()
        {
            if (lightShaftWorldPositions == null || lightShaftWorldPositions.Length == 0) return;

            Sprite shaftSp = CreateSmoothGodRaySprite();
            Shader addSh = Shader.Find("ThungLungVanMoc/2D/Map1C_AdditiveParticle") ?? Shader.Find("Sprites/Default");
            Material shaftMat = addSh != null ? new Material(addSh) : null;

            int n = lightShaftWorldPositions.Length;
            _shaftTransforms = new Transform[n];
            _shaftRenderers = new SpriteRenderer[n];
            _shaftBasePos = new Vector3[n];
            _shaftPhase = new float[n];

            for (int i = 0; i < n; i++)
            {
                GameObject go = new GameObject($"CanopyLightShaft_{i:00}");
                go.transform.SetParent(transform, false);
                go.transform.position = lightShaftWorldPositions[i];
                go.transform.localScale = new Vector3(1.85f + (i % 3) * 0.32f, 2.35f + (i % 2) * 0.35f, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = shaftSp;
                if (shaftMat != null) sr.sharedMaterial = shaftMat;
                sr.color = new Color(0.68f, 0.98f, 0.86f, 0.08f);
                sr.sortingLayerName = "Canopy";
                sr.sortingOrder = 10;

                _shaftTransforms[i] = go.transform;
                _shaftRenderers[i] = sr;
                _shaftBasePos[i] = lightShaftWorldPositions[i];
                _shaftPhase[i] = i * 1.37f;
            }
        }

        /// <summary>
        /// Generates a silky smooth anti-aliased diagonal canopy god-ray texture (Bilinear filtered)
        /// so volumetric rays blend softly over crisp 64 PPU pixel art without giant blocky pixels.
        /// </summary>
        private Sprite CreateSmoothGodRaySprite()
        {
            const int w = 128;
            const int h = 256;
            _smoothShaftTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = bottom, 1 = top
                // Soft vertical fade-in at top & gentle feather-out at bottom
                float vertFade = Mathf.Sin(v * Mathf.PI);
                vertFade = Mathf.Pow(Mathf.Clamp01(vertFade), 0.72f) * (0.45f + 0.55f * v);

                // Diagonal beam center shifts right as y goes down (148-degree sunlight matching cast shadows!)
                float centerU = Mathf.Lerp(0.72f, 0.28f, v);
                float halfWidth = Mathf.Lerp(0.24f, 0.14f, v);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float dist = Mathf.Abs(u - centerU) / halfWidth;
                    float core = Mathf.Exp(-dist * dist * 2.4f);

                    // Subtle fine ray striations inside the shaft
                    float ribbon = 0.76f + 0.24f * Mathf.Sin((u - centerU) * 38f);
                    float edgeMask = Mathf.SmoothStep(0f, 0.08f, u) * Mathf.SmoothStep(1f, 0.92f, u);

                    float a = Mathf.Clamp01(core * vertFade * ribbon * edgeMask);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }

            _smoothShaftTex.SetPixels(px);
            _smoothShaftTex.Apply(false, false);

            _smoothShaftSprite = Sprite.Create(
                _smoothShaftTex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                64f);
            return _smoothShaftSprite;
        }
    }
}
