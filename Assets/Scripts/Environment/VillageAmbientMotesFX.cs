using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Lightweight ambient micro-life controller (no scene rebuild required!):
    /// - Map1A_MocKhe: gentle golden daylight pollen / sun-motes drifting across the village (fades out at dusk/night)
    ///   plus subtle fireflies near the Spirit Lake &amp; SE pond at dusk/night!
    /// - Map1B_SwordGlade: gentle warm-lime fireflies drifting along the western forest path &amp; water edge.
    /// Zero allocations per frame; strictly uses TwoConstants on all 9 VelocityOverLifetime axes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillageAmbientMotesFX : MonoBehaviour
    {
        private static VillageAmbientMotesFX _instance;

        private ParticleSystem _pollenPs;
        private ParticleSystem _fireflyPs;
        private Material _moteMat;
        private Texture2D _moteTex;
        private string _activeScene = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("[VillageAmbientMotesFX]");
            _instance = go.AddComponent<VillageAmbientMotesFX>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            if (transform.parent != null) transform.SetParent(null, worldPositionStays: true);
            DontDestroyOnLoad(gameObject);
            BuildSharedMaterial();
            BuildParticleSystems();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ConfigureForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_moteMat != null) Destroy(_moteMat);
            if (_moteTex != null) Destroy(_moteTex);
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ConfigureForScene(scene.name);
        }

        private void BuildSharedMaterial()
        {
            // Crisp 4x4 soft-edge pixel mote texture
            const int sz = 4;
            _moteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool corner = (x == 0 || x == 3) && (y == 0 || y == 3);
                    _moteTex.SetPixel(x, y, corner ? new Color(1f, 1f, 1f, 0.25f) : Color.white);
                }
            }
            _moteTex.Apply(false, true);

            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _moteMat = new Material(sh) { mainTexture = _moteTex };
        }

        private void BuildParticleSystems()
        {
            _pollenPs = CreateChildSystem("Map1A_DaylightPollen",
                new Color(1.00f, 0.96f, 0.72f, 0.62f),
                new Color(0.92f, 1.00f, 0.80f, 0.45f),
                0.08f, 0.14f, 4.5f, 7.2f, 36, new Vector3(42f, 30f, 0.1f));

            _fireflyPs = CreateChildSystem("Ambient_Fireflies",
                new Color(0.86f, 1.00f, 0.56f, 0.88f),
                new Color(1.00f, 0.92f, 0.46f, 0.78f),
                0.09f, 0.15f, 3.0f, 5.0f, 18, new Vector3(14f, 10f, 0.1f));
        }

        private ParticleSystem CreateChildSystem(
            string childName, Color colA, Color colB, float minSz, float maxSz,
            float minLife, float maxLife, int maxCount, Vector3 boxScale)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSz, maxSz);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.maxParticles = maxCount;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxScale;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants!
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.24f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.06f, 0.16f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.28f),
                    new GradientAlphaKey(0.45f, 0.56f),
                    new GradientAlphaKey(0.90f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sharedMaterial = _moteMat;
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 8;
            }
            return ps;
        }

        private void ConfigureForScene(string sceneName)
        {
            _activeScene = sceneName ?? string.Empty;
            bool is1A = string.Equals(_activeScene, "Map1A_MocKhe", System.StringComparison.OrdinalIgnoreCase);
            bool is1B = string.Equals(_activeScene, "Map1B_SwordGlade", System.StringComparison.OrdinalIgnoreCase);

            if (_pollenPs != null)
            {
                if (is1A)
                {
                    _pollenPs.transform.position = Vector3.zero;
                    var em = _pollenPs.emission;
                    em.rateOverTime = 5.5f;
                    _pollenPs.Play();
                }
                else
                {
                    _pollenPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (_fireflyPs != null)
            {
                if (is1B)
                {
                    // Gentle warm-lime fireflies hovering near Map 1B west path / forest clearing
                    _fireflyPs.transform.position = new Vector3(-7.5f, -0.5f, 0f);
                    var sh = _fireflyPs.shape;
                    sh.scale = new Vector3(11f, 9f, 0.1f);
                    var em = _fireflyPs.emission;
                    em.rateOverTime = 3.2f;
                    _fireflyPs.Play();
                }
                else if (is1A)
                {
                    // Nighttime fireflies around Spirit Lake (West)
                    _fireflyPs.transform.position = new Vector3(-20.0f, 4.0f, 0f);
                    var sh = _fireflyPs.shape;
                    sh.scale = new Vector3(16f, 12f, 0.1f);
                    var em = _fireflyPs.emission;
                    em.rateOverTime = 0f;
                    _fireflyPs.Play();
                }
                else
                {
                    _fireflyPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void Update()
        {
            if (_activeScene != "Map1A_MocKhe" || GameTimeOfDayManager.Instance == null) return;
            bool indoors = GameTimeOfDayManager.Instance.IsIndoors;
            TimePeriod p = GameTimeOfDayManager.Instance.CurrentPeriod;
            bool isDay = !indoors && (p == TimePeriod.Sang || p == TimePeriod.Trua || p == TimePeriod.Chieu);
            bool isDuskOrNight = !indoors && (p == TimePeriod.Chieu || p == TimePeriod.Toi);

            if (_pollenPs != null)
            {
                var em = _pollenPs.emission;
                em.rateOverTime = isDay ? (p == TimePeriod.Chieu ? 3.2f : 5.5f) : 0f;
            }
            if (_fireflyPs != null)
            {
                var em = _fireflyPs.emission;
                em.rateOverTime = isDuskOrNight ? (p == TimePeriod.Toi ? 3.5f : 1.6f) : 0f;
            }
        }
    }
}
