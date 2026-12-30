using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Spawns rising pixel embers (golden-orange sparks) and gentle drifting smoke puffs above a campfire
    /// using a single lightweight ParticleSystem buffer (1 draw call).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public class CampfireEmbersFX : MonoBehaviour
    {
        private struct ParticleItem
        {
            public bool Active;
            public bool IsSmoke;
            public Vector3 Pos;
            public float Age;
            public float Life;
            public float RiseSpeed;
            public float WindDriftX;
            public float SwayAmp;
            public float SwayFreq;
            public float Phase;
            public float BaseSize;
        }

        [SerializeField] private int maxItems = 24;
        [SerializeField] private float emberSpawnInterval = 0.20f;
        [SerializeField] private float smokeSpawnInterval = 0.46f;
        [SerializeField] private ParticleSystem smokeSystem;

        private ParticleSystem _ps;
        private ParticleSystem.Particle[] _emberBuffer;
        private ParticleSystem.Particle[] _smokeBuffer;
        private ParticleItem[] _items;
        private float _emberTimer;
        private float _smokeTimer;
        private bool _emitting = true;

        public void SetSmokeSystem(ParticleSystem ps)
        {
            smokeSystem = ps;
            if (smokeSystem != null && _items != null)
                ConfigureSystem(smokeSystem, _items.Length);
        }

        public void SetEmitting(bool emitting)
        {
            if (_emitting == emitting) return;
            _emitting = emitting;
            if (!_emitting)
            {
                if (_items != null)
                {
                    for (int i = 0; i < _items.Length; i++) _items[i].Active = false;
                }
                if (_ps != null) _ps.Clear();
                if (smokeSystem != null) smokeSystem.Clear();
            }
            else if (_items != null)
            {
                for (int i = 0; i < 4; i++) Spawn(isSmoke: false, randomAge: true);
                for (int i = 0; i < 3; i++) Spawn(isSmoke: true, randomAge: true);
                PushParticles();
            }
        }

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            int cap = Mathf.Max(8, maxItems);
            _items = new ParticleItem[cap];
            _emberBuffer = new ParticleSystem.Particle[cap];
            _smokeBuffer = new ParticleSystem.Particle[cap];
        }

        private void Start()
        {
            ConfigureSystem(_ps, _items.Length);
            if (smokeSystem != null)
                ConfigureSystem(smokeSystem, _items.Length);

            // Prewarm so fire already looks alive on the very first frame!
            if (_emitting)
            {
                for (int i = 0; i < 6; i++) Spawn(isSmoke: false, randomAge: true);
                for (int i = 0; i < 4; i++) Spawn(isSmoke: true, randomAge: true);
                PushParticles();
            }
        }

        private static void ConfigureSystem(ParticleSystem ps, int cap)
        {
            if (ps == null) return;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.maxParticles = cap;

            var emission = ps.emission;
            emission.enabled = false;
        }

        private void Update()
        {
            if (!_emitting) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _emberTimer -= dt;
            if (_emberTimer <= 0f)
            {
                Spawn(isSmoke: false, randomAge: false);
                _emberTimer = emberSpawnInterval * Random.Range(0.65f, 1.45f);
            }

            _smokeTimer -= dt;
            if (_smokeTimer <= 0f)
            {
                Spawn(isSmoke: true, randomAge: false);
                _smokeTimer = smokeSpawnInterval * Random.Range(0.80f, 1.30f);
            }

            for (int i = 0; i < _items.Length; i++)
            {
                if (!_items[i].Active) continue;
                ref ParticleItem it = ref _items[i];
                it.Age += dt;
                if (it.Age >= it.Life)
                {
                    it.Active = false;
                    continue;
                }
                float sway = Mathf.Sin(it.Age * it.SwayFreq + it.Phase) * it.SwayAmp;
                it.Pos.x += (it.WindDriftX + sway) * dt;
                it.Pos.y += it.RiseSpeed * dt;
            }

            PushParticles();
        }

        private void Spawn(bool isSmoke, bool randomAge)
        {
            int slot = -1;
            for (int i = 0; i < _items.Length; i++)
                if (!_items[i].Active) { slot = i; break; }
            if (slot < 0) return;

            float life = isSmoke ? Random.Range(1.8f, 2.7f) : Random.Range(0.85f, 1.55f);
            float rise = isSmoke ? Random.Range(0.45f, 0.72f) : Random.Range(0.75f, 1.25f);
            float wind = isSmoke ? Random.Range(0.18f, 0.34f) : Random.Range(0.12f, 0.30f);
            float age = randomAge ? Random.Range(0f, life * 0.8f) : 0f;

            Vector3 start = transform.position + new Vector3(
                Random.Range(-0.14f, 0.14f),
                isSmoke ? Random.Range(0.18f, 0.28f) : Random.Range(0.0f, 0.14f),
                0f);
            start.x += age * wind;
            start.y += age * rise;

            _items[slot] = new ParticleItem
            {
                Active = true,
                IsSmoke = isSmoke,
                Pos = start,
                Age = age,
                Life = life,
                RiseSpeed = rise,
                WindDriftX = wind,
                SwayAmp = isSmoke ? 0.14f : 0.28f,
                SwayFreq = isSmoke ? 2.2f : 5.4f,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                BaseSize = isSmoke ? Random.Range(0.28f, 0.44f) : Random.Range(0.055f, 0.085f)
            };
        }

        private void PushParticles()
        {
            int emberCount = 0;
            int smokeCount = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                if (!_items[i].Active) continue;
                ref ParticleItem it = ref _items[i];
                float t = Mathf.Clamp01(it.Age / it.Life);

                if (it.IsSmoke)
                {
                    float alpha = Mathf.Sin(t * Mathf.PI) * 0.28f;
                    Color col = new Color(0.86f, 0.84f, 0.81f, alpha);
                    float size = it.BaseSize * Mathf.Lerp(0.65f, 1.75f, t);
                    ParticleSystem.Particle p = new ParticleSystem.Particle
                    {
                        position = it.Pos,
                        startSize = size,
                        startColor = col,
                        startLifetime = 10f,
                        remainingLifetime = 10f
                    };
                    if (smokeSystem != null) _smokeBuffer[smokeCount++] = p;
                    else _emberBuffer[emberCount++] = p;
                }
                else
                {
                    // Hot yellow-white -> vivid amber -> deep red-orange ash
                    Color col = t < 0.35f
                        ? Color.Lerp(new Color(1.0f, 0.96f, 0.65f, 1f), new Color(1.0f, 0.62f, 0.18f, 0.96f), t / 0.35f)
                        : Color.Lerp(new Color(1.0f, 0.62f, 0.18f, 0.96f), new Color(0.88f, 0.24f, 0.08f, 0f), (t - 0.35f) / 0.65f);
                    float size = it.BaseSize * Mathf.Lerp(1.0f, 0.45f, t);
                    _emberBuffer[emberCount++] = new ParticleSystem.Particle
                    {
                        position = it.Pos,
                        startSize = size,
                        startColor = col,
                        startLifetime = 10f,
                        remainingLifetime = 10f
                    };
                }
            }
            _ps.SetParticles(_emberBuffer, emberCount);
            if (smokeSystem != null)
                smokeSystem.SetParticles(_smokeBuffer, smokeCount);
        }
    }
}
