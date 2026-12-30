using System.Collections.Generic;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Spawns pixel leaves directly inside real tree canopies, flutters them downward
    /// onto the ground beside each tree, lets them rest briefly, and fades them out.
    /// Uses a single ParticleSystem buffer for 1-draw-call rendering.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public class TreeCanopyLeafDropper : MonoBehaviour
    {
        private struct TreeSource
        {
            public Vector2 RootPos;
            public float HalfWidth;
            public float CanopyMinY;
            public float CanopyMaxY;
            public int PrimaryFrame;
            public int AltFrame;
        }

        private struct LeafState
        {
            public bool Active;
            public Vector3 Pos;
            public float LandY;
            public float DriftX;
            public float FallSpeed;
            public float SwayAmp;
            public float SwayFreq;
            public float Phase;
            public float Age;
            public float RestTimer;
            public float RestDuration;
            public float Size;
            public float RotZ;
            public int FrameIndex;
        }

        [Header("Leaf Spawning")]
        [SerializeField] private int maxLeaves = 48;
        [SerializeField] private float spawnInterval = 0.22f;
        [SerializeField] private int prewarmCount = 22;

        [Header("Motion & Ground Settling")]
        [SerializeField] private float minFallSpeed = 0.36f;
        [SerializeField] private float maxFallSpeed = 0.58f;
        [SerializeField] private float minDriftX = 0.10f;
        [SerializeField] private float maxDriftX = 0.28f;
        [SerializeField] private float minRestDuration = 1.2f;
        [SerializeField] private float maxRestDuration = 2.4f;
        [SerializeField] private float fadeOutDuration = 0.8f;

        private ParticleSystem _ps;
        private ParticleSystem.Particle[] _particles;
        private LeafState[] _leaves;
        private readonly List<TreeSource> _trees = new List<TreeSource>(128);
        private readonly List<int> _nearIndices = new List<int>(64);
        private float _spawnTimer;
        private Camera _cam;

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            EnsurePool();
            CollectTrees();
        }

        private void Start()
        {
            _cam = Camera.main;
            ConfigureParticleSystem();
            Prewarm();
            PushParticles();
        }

        private void EnsurePool()
        {
            int cap = Mathf.Max(8, maxLeaves);
            if (_leaves == null || _leaves.Length != cap)
            {
                _leaves = new LeafState[cap];
                _particles = new ParticleSystem.Particle[cap];
            }
        }

        private void ConfigureParticleSystem()
        {
            if (_ps == null) return;
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.maxParticles = _leaves.Length;

            var emission = _ps.emission;
            emission.enabled = false;

            var tsa = _ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 4;
            tsa.numTilesY = 1;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            tsa.cycleCount = 1;
        }

        private void CollectTrees()
        {
            _trees.Clear();
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || sr.sprite == null) continue;
                string nameLower = sr.sprite.name.ToLowerInvariant();
                if (!nameLower.StartsWith("tree_")) continue;

                Bounds b = sr.bounds;
                float h = b.size.y;
                float hw = b.size.x * 0.44f;

                int primary = 0;
                int alt = 3;
                if (nameLower.Contains("pine") || nameLower.Contains("forest_tall") || nameLower.Contains("tiny"))
                {
                    primary = 2; // cool pine needle sprig
                    alt = 0;
                }
                else if (nameLower.Contains("birch") || nameLower.Contains("compact"))
                {
                    primary = 1; // sunlit olive-gold leaf
                    alt = 3;
                }

                _trees.Add(new TreeSource
                {
                    RootPos = new Vector2(sr.transform.position.x, sr.transform.position.y),
                    HalfWidth = hw,
                    CanopyMinY = sr.transform.position.y + h * 0.42f,
                    CanopyMaxY = sr.transform.position.y + h * 0.86f,
                    PrimaryFrame = primary,
                    AltFrame = alt
                });
            }
        }

        private void Prewarm()
        {
            if (_trees.Count == 0) return;
            int count = Mathf.Min(prewarmCount, _leaves.Length);
            for (int i = 0; i < count; i++)
            {
                int slot = SpawnLeaf(randomProgress: true);
                if (slot < 0) break;
            }
        }

        private void Update()
        {
            if (_trees.Count == 0) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                SpawnLeaf(randomProgress: false);
                _spawnTimer = spawnInterval * Random.Range(0.70f, 1.35f);
            }

            for (int i = 0; i < _leaves.Length; i++)
            {
                if (!_leaves[i].Active) continue;
                ref LeafState lf = ref _leaves[i];
                lf.Age += dt;

                if (lf.Pos.y > lf.LandY)
                {
                    // Airborne fluttering descent from canopy to ground
                    float sway = Mathf.Sin(lf.Age * lf.SwayFreq + lf.Phase) * lf.SwayAmp;
                    lf.Pos.x += (lf.DriftX + sway) * dt;
                    lf.Pos.y = Mathf.Max(lf.LandY, lf.Pos.y - lf.FallSpeed * dt);
                    lf.RotZ = Mathf.Sin(lf.Age * lf.SwayFreq * 1.1f + lf.Phase) * 32f;
                }
                else
                {
                    // Landed on ground: rest quietly then fade out
                    lf.RestTimer += dt;
                    if (lf.RestTimer >= lf.RestDuration + fadeOutDuration)
                    {
                        lf.Active = false;
                    }
                }
            }

            PushParticles();
        }

        private int SpawnLeaf(bool randomProgress)
        {
            int slot = -1;
            for (int i = 0; i < _leaves.Length; i++)
            {
                if (!_leaves[i].Active) { slot = i; break; }
            }
            if (slot < 0) return -1;

            TreeSource tree = PickTreeNearCamera();
            float startX = tree.RootPos.x + Random.Range(-tree.HalfWidth, tree.HalfWidth);
            float startY = Random.Range(tree.CanopyMinY, tree.CanopyMaxY);
            float landY = tree.RootPos.y + Random.Range(-0.42f, 0.14f);
            float driftX = Random.Range(minDriftX, maxDriftX);
            float fallSpeed = Random.Range(minFallSpeed, maxFallSpeed);
            float restDur = Random.Range(minRestDuration, maxRestDuration);
            float age = 0f;
            float restTimer = 0f;

            if (randomProgress)
            {
                float fallDist = Mathf.Max(0.2f, startY - landY);
                float fallTime = fallDist / fallSpeed;
                float t = Random.Range(0f, fallTime + restDur * 0.7f);
                if (t < fallTime)
                {
                    startY -= t * fallSpeed;
                    startX += t * driftX;
                    age = t;
                }
                else
                {
                    startY = landY;
                    startX += fallTime * driftX;
                    age = t;
                    restTimer = t - fallTime;
                }
            }

            _leaves[slot] = new LeafState
            {
                Active = true,
                Pos = new Vector3(startX, startY, 0f),
                LandY = landY,
                DriftX = driftX,
                FallSpeed = fallSpeed,
                SwayAmp = Random.Range(0.22f, 0.48f),
                SwayFreq = Random.Range(2.1f, 3.6f),
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Age = age,
                RestTimer = restTimer,
                RestDuration = restDur,
                Size = Random.Range(0.28f, 0.40f),
                RotZ = 0f,
                FrameIndex = (Random.value < 0.78f) ? tree.PrimaryFrame : tree.AltFrame
            };
            return slot;
        }

        private TreeSource PickTreeNearCamera()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && Random.value < 0.75f)
            {
                Vector3 c = _cam.transform.position;
                float viewHalfH = _cam.orthographicSize + 2.5f;
                float viewHalfW = viewHalfH * _cam.aspect + 2.5f;
                _nearIndices.Clear();
                for (int i = 0; i < _trees.Count; i++)
                {
                    Vector2 p = _trees[i].RootPos;
                    if (Mathf.Abs(p.x - c.x) <= viewHalfW && Mathf.Abs(p.y - c.y) <= viewHalfH)
                        _nearIndices.Add(i);
                }
                if (_nearIndices.Count > 0)
                    return _trees[_nearIndices[Random.Range(0, _nearIndices.Count)]];
            }
            return _trees[Random.Range(0, _trees.Count)];
        }

        private void PushParticles()
        {
            int count = 0;
            for (int i = 0; i < _leaves.Length; i++)
            {
                if (!_leaves[i].Active) continue;
                ref LeafState lf = ref _leaves[i];

                float alpha = 1f;
                if (lf.Age < 0.25f)
                    alpha = lf.Age / 0.25f;
                else if (lf.RestTimer > lf.RestDuration)
                    alpha = 1f - Mathf.Clamp01((lf.RestTimer - lf.RestDuration) / fadeOutDuration);

                // Encode normalized 4-tile sheet frame into remainingLifetime/startLifetime
                // Unity evaluates textureSheetAnimation via (1 - remainingLifetime / startLifetime)
                // Because frameOverTime is linear 0..1 across 4 frames, wait: we use explicit UV via
                // startLifetime = 100f and remainingLifetime = 100f * (1 - (frame + 0.5) / 4).
                float frameNorm = (lf.FrameIndex + 0.5f) / 4f;
                var p = new ParticleSystem.Particle
                {
                    position = lf.Pos,
                    startSize = lf.Size,
                    rotation = lf.RotZ,
                    startColor = new Color(1f, 1f, 1f, alpha * 0.96f),
                    startLifetime = 100f,
                    remainingLifetime = 100f * (1f - frameNorm)
                };
                _particles[count++] = p;
            }
            _ps.SetParticles(_particles, count);
        }
    }
}
