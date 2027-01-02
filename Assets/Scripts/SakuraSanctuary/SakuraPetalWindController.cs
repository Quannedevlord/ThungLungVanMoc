using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.SakuraSanctuary
{
    /// <summary>
    /// Wind-driven cherry blossom petal &amp; sunlit meadow leaf system that genuinely lets petals/leaves
    /// flutter on organic breeze gusts, touch down onto the meadow/stone ground, rest visibly on the floor
    /// for several seconds, and fade smoothly back into a fixed zero-allocation pool!
    /// - Strictly zero per-frame Instantiate/Destroy allocations after Start().
    /// - Follows the active camera smoothly across the entire 84x62 sanctuary so every clearing feels alive.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SakuraPetalWindController : MonoBehaviour
    {
        [Header("32-PPU Straight-Alpha VFX Sprites")]
        [SerializeField] private Sprite[] petalSprites;
        [SerializeField] private Sprite[] leafSprites;

        [Header("Pool Sizing & World Clamp")]
        [SerializeField] private int airborneCount = 78;
        [SerializeField] private int settledPoolCount = 96;
        [SerializeField] private Vector2 worldMin = new Vector2(-41f, -30f);
        [SerializeField] private Vector2 worldMax = new Vector2(41f, 22f);

        private struct AirborneUnit
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 pos;
            public float altitude;      // Simulated height above landing spot (visual Y offset = altitude)
            public float fallSpeed;
            public float windScale;
            public float flutterFreq;
            public float flutterPhase;
            public float spinSpeed;
            public float baseScale;
            public float age;
            public float fadeInTime;
            public bool isLeaf;
            public Color baseTint;
        }

        private struct SettledUnit
        {
            public Transform tr;
            public SpriteRenderer sr;
            public float life;
            public float maxLife;
            public Color baseTint;
            public bool active;
        }

        private AirborneUnit[] _airborne;
        private SettledUnit[] _settled;
        private int _nextSettledIdx;
        private Camera _cam;
        private Material _unlitMat;
        private float _gustClock;

        public void Configure(Sprite[] petals, Sprite[] leaves, Vector2 boundsMin, Vector2 boundsMax)
        {
            petalSprites = petals;
            leafSprites = leaves;
            worldMin = boundsMin;
            worldMax = boundsMax;
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            _cam = Camera.main;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null) _unlitMat = new Material(sh);

            BuildPools();
        }

        private void OnDestroy()
        {
            if (_unlitMat != null) Destroy(_unlitMat);
        }

        private void BuildPools()
        {
            bool hasPetals = petalSprites != null && petalSprites.Length > 0;
            bool hasLeaves = leafSprites != null && leafSprites.Length > 0;
            if (!hasPetals && !hasLeaves) return;

            Transform airRoot = new GameObject("Airborne_PetalsAndLeaves").transform;
            airRoot.SetParent(transform, false);

            Transform groundRoot = new GameObject("GroundSettled_PetalsAndLeaves").transform;
            groundRoot.SetParent(transform, false);

            Vector2 center = _cam != null ? (Vector2)_cam.transform.position : Vector2.zero;

            _airborne = new AirborneUnit[Mathf.Max(12, airborneCount)];
            for (int i = 0; i < _airborne.Length; i++)
            {
                bool isLeaf = hasLeaves && (!hasPetals || (i % 4 == 0));
                Sprite sp = PickSprite(isLeaf);

                GameObject go = new GameObject(isLeaf ? $"AirLeaf_{i:00}" : $"AirPetal_{i:00}");
                go.transform.SetParent(airRoot, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                if (_unlitMat != null) sr.sharedMaterial = _unlitMat;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = isLeaf ? 6 : 7;

                _airborne[i] = new AirborneUnit
                {
                    tr = go.transform,
                    sr = sr,
                    isLeaf = isLeaf
                };
                RespawnAirborne(ref _airborne[i], center, prewarm: true);
            }

            _settled = new SettledUnit[Mathf.Max(16, settledPoolCount)];
            for (int i = 0; i < _settled.Length; i++)
            {
                GameObject go = new GameObject($"SettledFloor_{i:00}");
                go.transform.SetParent(groundRoot, false);
                go.SetActive(false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                if (_unlitMat != null) sr.sharedMaterial = _unlitMat;
                sr.sortingLayerName = "GroundDetail";
                sr.sortingOrder = 5;

                _settled[i] = new SettledUnit
                {
                    tr = go.transform,
                    sr = sr,
                    active = false
                };
            }

            // Pre-scatter a gentle layer of resting petals/leaves around initial view so floor feels organic from frame 1!
            int preScatter = Mathf.Min(28, _settled.Length / 2);
            for (int i = 0; i < preScatter; i++)
            {
                bool isLeaf = hasLeaves && (!hasPetals || (i % 4 == 0));
                Vector2 p = new Vector2(
                    Mathf.Clamp(center.x + Random.Range(-13f, 13f), worldMin.x, worldMax.x),
                    Mathf.Clamp(center.y + Random.Range(-8.5f, 8.5f), worldMin.y, worldMax.y));
                SpawnSettled(p, PickSprite(isLeaf), Random.Range(0f, 360f), Random.Range(0.24f, 0.38f),
                    PickTint(isLeaf), initialElapsed: Random.Range(0f, 5.5f));
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _airborne == null) return;
            if (_cam == null) _cam = Camera.main;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            _gustClock += dt;
            // Smooth spring mountain breeze with periodic gentle swells (right-to-left & slight downward drift)
            float gustWave = 0.5f + 0.5f * Mathf.Sin(_gustClock * 0.42f) * Mathf.Sin(_gustClock * 0.19f + 0.8f);
            float windX = 1.15f + 1.65f * gustWave;
            float windY = -0.22f - 0.18f * Mathf.Sin(_gustClock * 0.65f);

            Vector2 camCenter = _cam != null ? (Vector2)_cam.transform.position : Vector2.zero;
            float halfW = _cam != null ? (_cam.orthographicSize * _cam.aspect + 4.5f) : 15f;
            float halfH = _cam != null ? (_cam.orthographicSize + 3.5f) : 10f;

            // 1. Simulate airborne fluttering petals & leaves descending toward the ground
            for (int i = 0; i < _airborne.Length; i++)
            {
                ref AirborneUnit u = ref _airborne[i];
                u.age += dt;
                float t = u.age * u.flutterFreq + u.flutterPhase;

                float swirlX = Mathf.Sin(t * 1.35f) * 0.52f;
                float swirlY = Mathf.Cos(t * 1.05f) * 0.18f;

                u.pos.x += (windX * u.windScale + swirlX) * dt;
                u.pos.y += (windY * u.windScale + swirlY) * dt;
                u.altitude -= (u.fallSpeed * (0.85f + 0.25f * Mathf.Sin(t))) * dt;

                // Wrap gracefully back inside active camera envelope if blown far off-screen
                if (u.pos.x > camCenter.x + halfW + 2.5f || u.pos.x < camCenter.x - halfW - 4.5f ||
                    u.pos.y > camCenter.y + halfH + 4.5f || u.pos.y < camCenter.y - halfH - 3.5f)
                {
                    RespawnAirborne(ref u, camCenter, prewarm: false);
                    continue;
                }

                // Touchdown! Petal/leaf lands softly onto the meadow/path/stone ground!
                if (u.altitude <= 0f)
                {
                    bool inLandBounds = u.pos.x >= worldMin.x && u.pos.x <= worldMax.x &&
                                        u.pos.y >= worldMin.y && u.pos.y <= worldMax.y;
                    if (inLandBounds)
                    {
                        SpawnSettled(u.pos, u.sr.sprite, u.tr.eulerAngles.z, u.baseScale * 0.88f, u.baseTint, initialElapsed: 0f);
                    }
                    RespawnAirborne(ref u, camCenter, prewarm: false);
                    continue;
                }

                // Visual position rises by simulated altitude above landing spot
                u.tr.position = new Vector3(u.pos.x, u.pos.y + u.altitude, 0f);

                // Graceful 3D-like leaf flutter & gentle spin
                float flipY = 0.48f + 0.52f * Mathf.Abs(Mathf.Cos(t * 0.95f));
                u.tr.localScale = new Vector3(u.baseScale, u.baseScale * flipY, 1f);
                u.tr.Rotate(0f, 0f, u.spinSpeed * dt);

                float alpha = Mathf.Clamp01(u.age / Mathf.Max(0.05f, u.fadeInTime));
                Color c = u.baseTint;
                c.a = alpha * 0.94f;
                u.sr.color = c;
            }

            // 2. Tick ground-settled petals & leaves resting peacefully on the ground before softly fading
            for (int i = 0; i < _settled.Length; i++)
            {
                ref SettledUnit s = ref _settled[i];
                if (!s.active) continue;

                s.life += dt;
                if (s.life >= s.maxLife)
                {
                    s.active = false;
                    s.tr.gameObject.SetActive(false);
                    continue;
                }

                float rem = s.maxLife - s.life;
                float fade = rem < 1.8f ? Mathf.Clamp01(rem / 1.8f) : 1f;
                Color c = s.baseTint;
                c.a = fade * 0.82f;
                s.sr.color = c;
            }
        }

        private void RespawnAirborne(ref AirborneUnit u, Vector2 camCenter, bool prewarm)
        {
            float halfW = _cam != null ? (_cam.orthographicSize * _cam.aspect + 3.0f) : 14f;
            float halfH = _cam != null ? (_cam.orthographicSize + 2.5f) : 9f;

            u.sr.sprite = PickSprite(u.isLeaf);
            u.baseTint = PickTint(u.isLeaf);
            u.pos = new Vector2(
                camCenter.x + Random.Range(-halfW - 2.5f, halfW * 0.72f),
                camCenter.y + Random.Range(-halfH * 0.85f, halfH + 1.5f));
            u.altitude = prewarm ? Random.Range(0.35f, 6.2f) : Random.Range(3.8f, 7.6f);
            u.fallSpeed = u.isLeaf ? Random.Range(0.58f, 0.95f) : Random.Range(0.46f, 0.82f);
            u.windScale = Random.Range(0.75f, 1.32f);
            u.flutterFreq = Random.Range(1.8f, 3.4f);
            u.flutterPhase = Random.Range(0f, Mathf.PI * 2f);
            u.spinSpeed = Random.Range(-85f, 85f);
            u.baseScale = u.isLeaf ? Random.Range(0.28f, 0.42f) : Random.Range(0.24f, 0.40f);
            u.age = prewarm ? 0.6f : 0f;
            u.fadeInTime = 0.45f;

            u.tr.position = new Vector3(u.pos.x, u.pos.y + u.altitude, 0f);
            u.tr.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            u.tr.localScale = Vector3.one * u.baseScale;
        }

        private void SpawnSettled(Vector2 groundPos, Sprite sp, float rotZ, float scale, Color tint, float initialElapsed)
        {
            if (_settled == null || _settled.Length == 0 || sp == null) return;
            ref SettledUnit s = ref _settled[_nextSettledIdx];
            _nextSettledIdx = (_nextSettledIdx + 1) % _settled.Length;

            s.sr.sprite = sp;
            s.baseTint = tint;
            s.tr.position = new Vector3(groundPos.x, groundPos.y, 0f);
            s.tr.rotation = Quaternion.Euler(0f, 0f, rotZ);
            // Flatten slightly in Y so settled petals/leaves lie naturally flat on 3/4 top-down grass!
            s.tr.localScale = new Vector3(scale, scale * 0.68f, 1f);
            s.life = initialElapsed;
            s.maxLife = Random.Range(7.5f, 13.5f);
            s.active = true;
            s.tr.gameObject.SetActive(true);
            Color c = tint;
            c.a = 0.82f;
            s.sr.color = c;
        }

        private Sprite PickSprite(bool isLeaf)
        {
            if (isLeaf && leafSprites != null && leafSprites.Length > 0)
                return leafSprites[Random.Range(0, leafSprites.Length)];
            if (petalSprites != null && petalSprites.Length > 0)
                return petalSprites[Random.Range(0, petalSprites.Length)];
            return null;
        }

        private static Color PickTint(bool isLeaf)
        {
            if (isLeaf)
                return Color.Lerp(new Color(0.86f, 1.00f, 0.80f, 1f), new Color(1.00f, 0.98f, 0.78f, 1f), Random.value);
            return Color.Lerp(new Color(1.00f, 0.94f, 0.97f, 1f), new Color(1.00f, 0.82f, 0.90f, 1f), Random.value);
        }
    }
}
