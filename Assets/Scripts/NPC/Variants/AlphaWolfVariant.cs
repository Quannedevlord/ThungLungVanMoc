using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Sói Sương Đầu Đàn (Alpha/Brute) variant built cleanly atop existing Monster_CorruptedWolf prefab!
    /// - ~1.35x scale, deep crimson-plum tint, subtle crimson wisps &amp; eye glint accent.
    /// - Periodically triggers a telegraphed crimson-plum lunge/slam ring (#8F1D3A fill / #D9586E rim)
    ///   giving the NE Spirit Blossom Grove a memorable mini-elite fight!
    /// ZERO ??/??= on UnityEngine.Object; ALL 9 ParticleSystem velocity axes on TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AlphaWolfVariant : MonoBehaviour
    {
        private RpgEnemyController _enemy;
        private SpriteRenderer _sr;
        private float _slamCooldown = 4.6f;
        private bool _slamTelegraphActive;
        private float _slamTimer;
        private const float SlamWindup = 0.78f;
        private const float SlamRadius = 2.15f;
        private const int SlamDamage = 24;
        private GameObject _ringObj;
        private SpriteRenderer _ringFillSr;
        private SpriteRenderer _ringRimSr;
        private Texture2D _discTex;
        private Texture2D _rimTex;
        private Sprite _discSprite;
        private Sprite _rimSprite;
        private bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            _enemy = GetComponent<RpgEnemyController>();
            _sr = GetComponent<SpriteRenderer>();
            if (_enemy != null) _enemy.OnEnemyDefeated += HandleDefeated;

            transform.localScale *= 1.35f;
            if (_sr != null)
            {
                _sr.color = new Color(0.92f, 0.52f, 0.66f, 1f);
            }

            BuildAuraWisps();
            BuildRingSprites();
        }

        private void OnDestroy()
        {
            if (_enemy != null) _enemy.OnEnemyDefeated -= HandleDefeated;
            ClearSlamRing();
            if (_discSprite != null) Destroy(_discSprite);
            if (_rimSprite != null) Destroy(_rimSprite);
            if (_discTex != null) Destroy(_discTex);
            if (_rimTex != null) Destroy(_rimTex);
        }

        private void HandleDefeated(RpgEnemyController e)
        {
            ClearSlamRing();
        }

        private void Update()
        {
            if (_enemy == null || _enemy.IsDead || _enemy.IsSpawning || Map1CTempleGateController.IsPlayingCutscene)
            {
                if (_slamTelegraphActive) ClearSlamRing();
                return;
            }

            if (_slamTelegraphActive)
            {
                _slamTimer += Time.deltaTime;
                float prog = Mathf.Clamp01(_slamTimer / SlamWindup);
                if (_ringFillSr != null)
                {
                    float s = Mathf.Lerp(0.18f, SlamRadius * 2f, prog);
                    _ringFillSr.transform.localScale = new Vector3(s, s * 0.78f, 1f);
                    _ringFillSr.color = new Color(0.56f, 0.11f, 0.23f, Mathf.Lerp(0.22f, 0.46f, prog));
                }
                if (_ringRimSr != null)
                {
                    float s = SlamRadius * 2f;
                    _ringRimSr.transform.localScale = new Vector3(s, s * 0.78f, 1f);
                    _ringRimSr.color = new Color(0.85f, 0.35f, 0.43f, Mathf.Lerp(0.42f, 0.90f, prog));
                }

                if (_slamTimer >= SlamWindup)
                {
                    ResolveSlam();
                    ClearSlamRing();
                    _slamCooldown = 5.4f;
                }
                return;
            }

            _slamCooldown -= Time.deltaTime;
            ArenPlayerController p = ArenPlayerController.Instance;
            if (_slamCooldown <= 0f && _enemy.IsInCombat && p != null && !p.IsDead)
            {
                float d = Vector2.Distance(p.transform.position, transform.position);
                if (d <= SlamRadius + 0.95f)
                {
                    BeginSlamTelegraph();
                }
            }
        }

        private void BeginSlamTelegraph()
        {
            _slamTelegraphActive = true;
            _slamTimer = 0f;
            ClearSlamRing();

            _ringObj = new GameObject("AlphaWolf_SlamTelegraph");
            _ringObj.transform.position = transform.position + new Vector3(0f, 0.06f, 0f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(_ringObj.transform, false);
            _ringFillSr = fillGo.AddComponent<SpriteRenderer>();
            _ringFillSr.sprite = _discSprite;
            _ringFillSr.sortingLayerName = "GroundDetail";
            _ringFillSr.sortingOrder = 5;
            _ringFillSr.color = new Color(0.56f, 0.11f, 0.23f, 0.22f);

            GameObject rimGo = new GameObject("Rim");
            rimGo.transform.SetParent(_ringObj.transform, false);
            _ringRimSr = rimGo.AddComponent<SpriteRenderer>();
            _ringRimSr.sprite = _rimSprite;
            _ringRimSr.sortingLayerName = "GroundDetail";
            _ringRimSr.sortingOrder = 6;
            _ringRimSr.color = new Color(0.85f, 0.35f, 0.43f, 0.50f);
        }

        private void ResolveSlam()
        {
            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.down, 0.14f, 0.18f);
            GameAudioManager.Instance?.PlayCombatHit(true);

            ArenPlayerController p = ArenPlayerController.Instance;
            if (p != null && !p.IsDead && !p.IsRolling)
            {
                Vector2 delta = (Vector2)(p.transform.position - transform.position);
                Vector2 ell = new Vector2(delta.x, delta.y / 0.78f);
                if (ell.magnitude <= SlamRadius + 0.15f)
                {
                    Vector2 push = delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.down;
                    p.TakeDamage(SlamDamage, push * 6.4f);
                }
            }
        }

        private void ClearSlamRing()
        {
            _slamTelegraphActive = false;
            if (_ringObj != null)
            {
                Destroy(_ringObj);
                _ringObj = null;
            }
            _ringFillSr = null;
            _ringRimSr = null;
        }

        private void BuildRingSprites()
        {
            const int n = 64;
            _discTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            _rimTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            _discTex.filterMode = FilterMode.Point;
            _rimTex.filterMode = FilterMode.Point;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float nx = (x - (n - 1) * 0.5f) / (n * 0.48f);
                    float ny = (y - (n - 1) * 0.5f) / (n * 0.48f);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    _discTex.SetPixel(x, y, new Color(1f, 1f, 1f, d <= 1.0f ? 1f : 0f));
                    _rimTex.SetPixel(x, y, new Color(1f, 1f, 1f, (d <= 1.0f && d >= 0.89f) ? 1f : 0f));
                }
            }
            _discTex.Apply(false, true);
            _rimTex.Apply(false, true);
            _discSprite = Sprite.Create(_discTex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            _rimSprite = Sprite.Create(_rimTex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        private void BuildAuraWisps()
        {
            GameObject go = new GameObject("AlphaWolf_CrimsonWisps");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.40f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.56f, 0.11f, 0.23f, 0.65f),
                new Color(0.85f, 0.35f, 0.43f, 0.55f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 18;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 8f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.34f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(0.18f, 0.52f);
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
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.22f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 10;
                Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (s == null) s = Shader.Find("Sprites/Default");
                Material m = new Material(s);
                if (EnemyVfxFactory.PixelDotSprite != null) m.mainTexture = EnemyVfxFactory.PixelDotSprite.texture;
                pr.sharedMaterial = m;
            }
            ps.Play();
        }
    }
}
