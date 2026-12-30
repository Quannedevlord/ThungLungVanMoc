using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ThungLungVanMoc.Systems
{
    public enum MobVariantKind
    {
        Standard = 0,
        MistSlime = 1,
        AlphaWolf = 2
    }

    [Serializable]
    public struct SealClusterMobSpec
    {
        public EnemyArchetype archetype;
        public MobVariantKind variant;
        public Vector2 localOffset;
        public int hp;
        public int damage;
        public float speed;
        public int expReward;

        public SealClusterMobSpec(EnemyArchetype arch, MobVariantKind varKind, Vector2 offset, int hp, int dmg, float spd, int exp)
        {
            archetype = arch;
            variant = varKind;
            localOffset = offset;
            this.hp = hp;
            damage = dmg;
            speed = spd;
            expReward = exp;
        }
    }

    /// <summary>
    /// Handcrafted Void Seal Anchor Cluster inside Map 1C (Temple Gate):
    /// - Holds 1 Void Seal Crystal tinted to match its landmark biome (NO flat hexagonal shield, NO laser strings!).
    /// - Displays N small orbiting amethyst ward shards (N = living guards warding the crystal).
    ///   Each defeated guard pops 1 orbiting ward shard with a chime &amp; spark burst!
    /// - Supports optional 2-Wave ambush escalation (e.g. NW Trũng Sương Cổ spawns Wave 2 at 50% crystal HP!).
    /// - Supports Slime Sương (MistSlimeVariant), Sói Sương Đầu Đàn (AlphaWolfVariant), and Mắt Tinh Thể (Enemy_CrystalEye).
    /// - Once broken, crystal remains shattered permanently while respawning farm packs remain optional.
    /// ZERO ??/??= on UnityEngine.Object; ALL 9 ParticleSystem velocity axes on TwoConstants.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Map1CSealCluster : MonoBehaviour, IPlayerInteractable
    {
        [Header("Cluster Identity")]
        [SerializeField] private int clusterIndex;
        [SerializeField] private string displayName = "Ấn Tinh Thể";
        [SerializeField] private Color crystalAccentColor = new Color(0.56f, 0.44f, 0.86f, 1f);
        [SerializeField] private int crystalMaxHp = 130;
        [SerializeField] private int crystalExpReward = 130;
        [SerializeField] private SealClusterMobSpec[] mobSpecs;
        [SerializeField] private SealClusterMobSpec[] wave2MobSpecs;

        [Header("Visual Refs")]
        [SerializeField] private SpriteRenderer crystalRenderer;
        [SerializeField] private SpriteRenderer groundRuneRenderer;
        [SerializeField] private Light2D crystalLight;

        private readonly List<RpgEnemyController> _aliveGuards = new List<RpgEnemyController>();
        private readonly List<SpriteRenderer> _wardShards = new List<SpriteRenderer>();
        private Map1CTempleGateController _owner;
        private Map1CAssetLibrary _lib;
        private Transform _mobContainer;
        private Transform _wardContainer;

        private int _crystalHp;
        private bool _broken;
        private bool _warded = true;
        private bool _wave2Triggered;
        private bool _playerInRange;
        private float _hitFlashTimer;
        private float _wardMsgCooldown;
        private float _animTime;
        private GUIStyle _promptStyle;

        public int ClusterIndex => clusterIndex;
        public string DisplayName => displayName;
        public Color CrystalAccentColor => crystalAccentColor;
        public bool IsBroken => _broken;
        public bool IsWarded => !_broken && _warded;
        public int AliveGuardCount
        {
            get
            {
                PruneDeadGuards();
                return _aliveGuards.Count;
            }
        }
        public bool HasAggroedGuard
        {
            get
            {
                PruneDeadGuards();
                ArenPlayerController p = ArenPlayerController.Instance;
                if (p == null || p.IsDead) return false;
                for (int i = 0; i < _aliveGuards.Count; i++)
                {
                    RpgEnemyController e = _aliveGuards[i];
                    if (e != null && (e.IsInCombat || Vector2.Distance(e.transform.position, p.transform.position) <= 6.2f))
                        return true;
                }
                return false;
            }
        }

        public void Configure(
            int index,
            string title,
            Color accentColor,
            int hp,
            int expReward,
            SealClusterMobSpec[] specs,
            SealClusterMobSpec[] wave2Specs,
            SpriteRenderer crySr,
            SpriteRenderer groundSr,
            Light2D light2d)
        {
            clusterIndex = index;
            displayName = title;
            crystalAccentColor = accentColor;
            crystalMaxHp = Mathf.Max(40, hp);
            crystalExpReward = Mathf.Max(20, expReward);
            mobSpecs = specs;
            wave2MobSpecs = wave2Specs;
            crystalRenderer = crySr;
            groundRuneRenderer = groundSr;
            crystalLight = light2d;
        }

        public void InitializeRuntime(Map1CTempleGateController owner, Map1CAssetLibrary lib, bool alreadyBroken)
        {
            _owner = owner;
            _lib = lib;
            _broken = alreadyBroken;
            _wave2Triggered = alreadyBroken;
            _crystalHp = crystalMaxHp;

            if (_mobContainer == null)
            {
                Transform existing = transform.Find("Cluster_Guards_Runtime");
                if (existing != null) _mobContainer = existing;
                else
                {
                    GameObject go = new GameObject("Cluster_Guards_Runtime");
                    go.transform.SetParent(transform, false);
                    _mobContainer = go.transform;
                }
            }
            if (_wardContainer == null)
            {
                Transform existing = transform.Find("Orbiting_Ward_Shards");
                if (existing != null) _wardContainer = existing;
                else
                {
                    GameObject go = new GameObject("Orbiting_Ward_Shards");
                    go.transform.SetParent(transform, false);
                    _wardContainer = go.transform;
                }
            }

            ApplyCrystalVisualState();
            RespawnGuardPack(skipIfPlayerNear: false);
        }

        public void RespawnGuardPack(bool skipIfPlayerNear)
        {
            ClearAliveGuards();
            _wave2Triggered = _broken;
            if (mobSpecs == null || mobSpecs.Length == 0) return;

            ArenPlayerController player = ArenPlayerController.Instance;
            if (skipIfPlayerNear && player != null && Vector2.Distance(player.transform.position, transform.position) < 4.8f)
            {
                if (!_broken) _warded = false;
                SyncWardShards();
                ApplyCrystalVisualState();
                return;
            }

            SpawnWaveSpecs(mobSpecs, waveTag: "W1");
            _warded = !_broken && _aliveGuards.Count > 0;
            SyncWardShards();
            ApplyCrystalVisualState();
        }

        private void SpawnWaveSpecs(SealClusterMobSpec[] specs, string waveTag)
        {
            if (specs == null) return;
            for (int i = 0; i < specs.Length; i++)
            {
                SealClusterMobSpec spec = specs[i];
                GameObject prefab = null;
                if (spec.archetype == EnemyArchetype.CrystalEye && _lib != null && _lib.crystalEyePrefab != null)
                    prefab = _lib.crystalEyePrefab;
                else
                    prefab = GameEnemyConfig.LoadPrefab(spec.archetype);

                if (prefab == null) continue;

                Vector3 spawnPos = transform.position + new Vector3(spec.localOffset.x, spec.localOffset.y, 0f);
                // Keep clear of solid campfires
                IReadOnlyList<CheckpointInteractable> cps = CheckpointManager.SceneCheckpoints;
                bool nearCp = false;
                if (cps != null)
                {
                    for (int c = 0; c < cps.Count; c++)
                    {
                        if (cps[c] != null && Vector2.Distance(spawnPos, cps[c].transform.position) < 3.6f)
                        {
                            nearCp = true;
                            break;
                        }
                    }
                }
                if (nearCp) continue;

                GameObject inst = Instantiate(prefab, spawnPos, Quaternion.identity, _mobContainer);
                inst.name = $"Seal{clusterIndex + 1}_{waveTag}_{spec.variant}_{spec.archetype}_{i + 1}";

                RpgEnemyController ctrl = inst.GetComponent<RpgEnemyController>();
                if (ctrl == null) ctrl = inst.AddComponent<RpgEnemyController>();
                float range = spec.archetype == EnemyArchetype.CorruptedWolf ? 1.72f :
                              (spec.archetype == EnemyArchetype.CrystalEye ? 6.4f : 1.05f);
                float aggro = spec.variant == MobVariantKind.AlphaWolf ? 7.4f :
                              (spec.archetype == EnemyArchetype.CrystalEye ? 8.4f : 6.4f);
                ctrl.ConfigurePreset(spec.hp, spec.speed, aggro, range, spec.damage, false);
                ctrl.SetExpDropRange(spec.expReward, spec.expReward + 4);
                ctrl.ConfigureArchetype(spec.archetype, playSpawnRift: true, destroyWhenDead: true);

                if (spec.archetype == EnemyArchetype.CrystalEye)
                {
                    CrystalEyeEnemyBehavior eye = inst.GetComponent<CrystalEyeEnemyBehavior>();
                    if (eye != null) eye.ConfigureCombat(spec.speed, spec.damage, 2.2f);
                }

                if (spec.variant == MobVariantKind.MistSlime)
                {
                    MistSlimeVariant mist = inst.GetComponent<MistSlimeVariant>();
                    if (mist == null) mist = inst.AddComponent<MistSlimeVariant>();
                    mist.Initialize(_lib != null ? _lib.vfxMistPuddle : null);
                }
                else if (spec.variant == MobVariantKind.AlphaWolf)
                {
                    AlphaWolfVariant alpha = inst.GetComponent<AlphaWolfVariant>();
                    if (alpha == null) alpha = inst.AddComponent<AlphaWolfVariant>();
                    alpha.Initialize();
                }

                ctrl.EnsureMapShadowAttached();
                ctrl.OnEnemyDefeated += HandleGuardDefeated;
                _aliveGuards.Add(ctrl);
            }
        }

        private void HandleGuardDefeated(RpgEnemyController enemy)
        {
            if (enemy != null) enemy.OnEnemyDefeated -= HandleGuardDefeated;
            _aliveGuards.Remove(enemy);
            PruneDeadGuards();

            // Pop 1 orbiting amethyst ward shard with crisp chime & spark burst!
            if (!_broken && _wardShards.Count > 0)
            {
                SpriteRenderer popped = _wardShards[_wardShards.Count - 1];
                if (popped != null)
                {
                    SpawnSparkBurst(popped.transform.position, crystalAccentColor, new Color(0.86f, 0.94f, 0.98f, 1f), 9, 1.0f, 2.4f);
                    Destroy(popped.gameObject);
                }
                _wardShards.RemoveAt(_wardShards.Count - 1);
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Skill_Equip);
            }

            if (!_broken && _warded && _aliveGuards.Count == 0)
            {
                _warded = false;
                SyncWardShards();
                ApplyCrystalVisualState();
                SpawnSparkBurst(transform.position + new Vector3(0f, 0.90f, 0f), new Color(0.45f, 0.86f, 0.86f, 1f), crystalAccentColor, 14, 1.4f, 3.2f);
                EscMenuHud.ShowToast($"Kết giới {displayName} đã mở — hãy phá hủy Ấn Tinh Thể!", 2.5f);
            }
        }

        private void SyncWardShards()
        {
            if (_wardContainer == null) return;
            for (int i = _wardShards.Count - 1; i >= 0; i--)
                if (_wardShards[i] != null) Destroy(_wardShards[i].gameObject);
            _wardShards.Clear();

            if (_broken || !_warded) return;
            PruneDeadGuards();
            int count = _aliveGuards.Count;
            Sprite shardSp = (_lib != null && _lib.vfxWardShard != null)
                ? _lib.vfxWardShard
                : EnemyVfxFactory.PixelDotSprite;

            for (int i = 0; i < count; i++)
            {
                GameObject sGo = new GameObject($"WardShard_{i}");
                sGo.transform.SetParent(_wardContainer, false);
                sGo.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
                SpriteRenderer sr = sGo.AddComponent<SpriteRenderer>();
                sr.sprite = shardSp;
                sr.sortingLayerName = "AtmosphereFX";
                sr.sortingOrder = 12;
                sr.color = Color.Lerp(Color.white, crystalAccentColor, 0.42f);
                _wardShards.Add(sr);
            }
        }

        public void TakeHit(int damage, bool heavyOrCrit)
        {
            if (_broken) return;
            PruneDeadGuards();

            if (_warded && _aliveGuards.Count > 0)
            {
                if (Time.unscaledTime >= _wardMsgCooldown)
                {
                    _wardMsgCooldown = Time.unscaledTime + 1.6f;
                    GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                    EscMenuHud.ShowToast($"Hạ hết quái canh giữ ({_aliveGuards.Count} con) để phá vỡ {displayName}!", 2.2f);
                }
                _hitFlashTimer = 0.14f;
                SpawnSparkBurst(transform.position + new Vector3(0f, 0.95f, 0f), crystalAccentColor, new Color(0.85f, 0.45f, 0.50f, 1f), 6, 0.8f, 2.0f);
                return;
            }

            int actual = Mathf.Max(15, damage);
            _crystalHp -= actual;
            _hitFlashTimer = 0.16f;
            GameAudioManager.Instance?.PlayCombatHit(heavyOrCrit);
            if (CombatFeelManager.Instance != null)
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.08f, 0.10f);
            SpawnSparkBurst(transform.position + new Vector3(0f, 0.92f, 0f), new Color(0.45f, 0.86f, 0.86f, 1f), new Color(0.95f, 0.79f, 0.42f, 1f), 8, 1.0f, 2.5f);

            // 2-Wave Ambush Escalation when crystal hits 50% HP (used by NW Trũng Sương Cổ!)
            if (!_wave2Triggered && wave2MobSpecs != null && wave2MobSpecs.Length > 0 && _crystalHp > 0 && _crystalHp <= crystalMaxHp * 0.52f)
            {
                _wave2Triggered = true;
                SpawnSparkBurst(transform.position + new Vector3(0f, 0.92f, 0f), new Color(0.42f, 0.25f, 0.63f, 1f), new Color(0.85f, 0.35f, 0.43f, 1f), 18, 1.4f, 3.6f);
                SpawnWaveSpecs(wave2MobSpecs, waveTag: "W2");
                _warded = _aliveGuards.Count > 0;
                SyncWardShards();
                ApplyCrystalVisualState();
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast($"{displayName} bùng phát — đợt quái canh giữ thứ hai xuất hiện!", 3.2f);
                return;
            }

            if (_crystalHp <= 0)
            {
                ShatterCrystal();
            }
        }

        private void ShatterCrystal()
        {
            if (_broken) return;
            _broken = true;
            _warded = false;
            SyncWardShards();
            ApplyCrystalVisualState();

            Vector3 center = transform.position + new Vector3(0f, 0.85f, 0f);
            SpawnSparkBurst(center, new Color(0.42f, 0.86f, 0.86f, 1f), new Color(0.95f, 0.79f, 0.42f, 1f), 22, 1.6f, 4.4f);
            SpawnSparkBurst(center, crystalAccentColor, new Color(0.68f, 0.34f, 0.96f, 1f), 16, 1.4f, 3.6f);
            SpawnFlyingVioletShards(center);
            SpawnEnergyStreakToNorthGate(center);

            if (CombatFeelManager.Instance != null)
            {
                CombatFeelManager.Instance.TriggerHitstop(isHeavy: true);
                CombatFeelManager.Instance.TriggerCameraShake(Vector2.up, 0.17f, 0.24f);
            }

            if (_owner != null)
            {
                _owner.OnSealCrystalShattered(this, crystalExpReward);
            }
        }

        private void SpawnFlyingVioletShards(Vector3 origin)
        {
            GameObject go = new GameObject("VFX_SealVioletShards");
            go.transform.position = origin;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.75f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.40f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.74f, 0.42f, 1.0f, 1f),
                new Color(0.48f, 0.92f, 0.96f, 1f));
            main.gravityModifier = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16, 20) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.30f;

            // STRICT GUARDRAIL: ALL 9 VelocityOverLifetime axes on TwoConstants!
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            vel.y = new ParticleSystem.MinMaxCurve(0.55f, 1.45f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
                psr.sortingLayerName = "AtmosphereFX";
                psr.sortingOrder = 15;
            }
            ps.Play();
            Destroy(go, 1.25f);
        }

        private void SpawnEnergyStreakToNorthGate(Vector3 startWorld)
        {
            Vector3 targetGate = new Vector3(0.5f, 7.2f, 0f);
            GameObject streakGo = new GameObject("VFX_SealEnergyStreakToGate");
            streakGo.transform.position = startWorld;

            SpriteRenderer sr = streakGo.AddComponent<SpriteRenderer>();
            sr.sprite = (_lib != null && _lib.softSparkDiamond != null) ? _lib.softSparkDiamond : EnemyVfxFactory.PixelDotSprite;
            sr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            sr.color = new Color(0.76f, 0.48f, 1.0f, 0.96f);
            sr.sortingLayerName = "AtmosphereFX";
            sr.sortingOrder = 16;

            TrailRenderer tr = streakGo.AddComponent<TrailRenderer>();
            tr.time = 0.28f;
            tr.startWidth = 0.24f;
            tr.endWidth = 0.02f;
            tr.sharedMaterial = EnemyVfxFactory.UnlitSpriteMaterial;
            tr.sortingLayerName = "AtmosphereFX";
            tr.sortingOrder = 15;
            Gradient tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(new Color(0.86f, 0.58f, 1.0f), 0f), new GradientColorKey(new Color(0.42f, 0.90f, 0.94f), 1f) },
                new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = tg;

            streakGo.AddComponent<Map1CSealEnergyArc>().Launch(startWorld, targetGate);
        }

        private void ApplyCrystalVisualState()
        {
            if (crystalRenderer != null && _lib != null)
            {
                Sprite target = _broken ? _lib.sealCrystalShattered : _lib.sealCrystalActive;
                if (target != null) crystalRenderer.sprite = target;
                crystalRenderer.color = _broken
                    ? new Color(0.76f, 0.72f, 0.82f, 1f)
                    : Color.Lerp(Color.white, crystalAccentColor, 0.34f);
            }
            if (groundRuneRenderer != null)
            {
                Color c = crystalAccentColor;
                c.a = _broken ? 0.16f : (_warded ? 0.42f : 0.62f);
                groundRuneRenderer.color = c;
            }
            if (crystalLight != null)
            {
                crystalLight.color = _broken ? new Color(0.28f, 0.24f, 0.38f, 1f) : Color.Lerp(new Color(0.45f, 0.86f, 0.86f, 1f), crystalAccentColor, 0.45f);
                crystalLight.intensity = _broken ? 0f : (_warded ? 0.38f : 0.54f);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            ArenPlayerController p = ArenPlayerController.Instance;
            _playerInRange = !_broken && p != null && !p.IsDead &&
                             Vector2.Distance(p.transform.position, transform.position + new Vector3(0f, 0.3f, 0f)) <= 2.15f;

            _animTime += Time.deltaTime;
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (crystalRenderer != null)
                {
                    crystalRenderer.color = _hitFlashTimer > 0f
                        ? new Color(0.95f, 0.98f, 1f, 1f)
                        : (_broken ? new Color(0.76f, 0.72f, 0.82f, 1f) : Color.Lerp(Color.white, crystalAccentColor, 0.34f));
                }
            }

            if (_broken) return;

            // Animate orbiting amethyst ward shards cleanly around crystal core
            if (_wardShards.Count > 0)
            {
                float radiusX = 0.98f;
                float radiusY = 0.54f;
                for (int i = 0; i < _wardShards.Count; i++)
                {
                    SpriteRenderer sr = _wardShards[i];
                    if (sr == null) continue;
                    float ang = _animTime * 1.45f + (i * Mathf.PI * 2f / _wardShards.Count);
                    float ox = Mathf.Cos(ang) * radiusX;
                    float oy = 0.92f + Mathf.Sin(ang) * radiusY + 0.08f * Mathf.Sin(_animTime * 3.1f + i);
                    sr.transform.localPosition = new Vector3(ox, oy, 0f);
                    // Tuck behind crystal while orbiting across the back arc
                    sr.sortingOrder = Mathf.Sin(ang) > 0f ? 2 : 12;
                }
            }

            if (crystalLight != null)
            {
                float b = 0.84f + 0.16f * Mathf.Sin(_animTime * (_warded ? 2.1f : 4.0f));
                crystalLight.intensity = (_warded ? 0.38f : 0.54f) * b;
            }
            if (groundRuneRenderer != null && !_warded)
            {
                Color c = Color.Lerp(crystalAccentColor, new Color(0.45f, 0.88f, 0.86f, 1f), 0.45f);
                c.a = 0.48f + 0.18f * Mathf.Sin(_animTime * 4.2f);
                groundRuneRenderer.color = c;
            }
        }

        public bool CanInteract(ArenPlayerController player) =>
            !_broken && !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen && !Map1CTempleGateController.IsPlayingCutscene;

        public string GetInteractPrompt() =>
            IsWarded
                ? $"[Kết Giới] Hạ {AliveGuardCount} quái canh giữ"
                : "[E / Chém] Phá hủy Ấn Tinh Thể";

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            TakeHit(Mathf.CeilToInt(crystalMaxHp * 0.55f), heavyOrCrit: true);
        }

        private void ClearAliveGuards()
        {
            for (int i = _aliveGuards.Count - 1; i >= 0; i--)
            {
                RpgEnemyController e = _aliveGuards[i];
                if (e != null)
                {
                    e.OnEnemyDefeated -= HandleGuardDefeated;
                    Destroy(e.gameObject);
                }
            }
            _aliveGuards.Clear();
        }

        private void PruneDeadGuards()
        {
            for (int i = _aliveGuards.Count - 1; i >= 0; i--)
            {
                if (_aliveGuards[i] == null || _aliveGuards[i].IsDead)
                    _aliveGuards.RemoveAt(i);
            }
        }

        private void SpawnSparkBurst(Vector3 worldPos, Color colA, Color colB, int count, float minSpd, float maxSpd)
        {
            GameObject go = new GameObject("Map1C_SealSparkBurst");
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.55f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpd, maxSpd);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 2, 32)) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.22f;

            // STRICT Unity 6 guardrail: ALL 9 velocity axes on TwoConstants
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.65f);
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
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.14f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sortingLayerName = "AtmosphereFX";
                pr.sortingOrder = 22;
                Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (s == null) s = Shader.Find("Sprites/Default");
                Material m = new Material(s);
                if (_lib != null && _lib.softSparkDiamond != null)
                    m.mainTexture = _lib.softSparkDiamond.texture;
                pr.sharedMaterial = m;
            }
            ps.Play();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !_playerInRange || _broken || EscMenuHud.IsMenuOpen ||
                DialogueBoxHud.IsDialogueOpen || Map1CTempleGateController.IsPlayingCutscene ||
                Map1CTempleGateController.IsAnyModalOpen)
                return;
            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.box)
                {
                    font = GameFontProvider.UiBoldFont,
                    fontSize = 16,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.95f, 0.90f, 0.78f, 1f);
            }
            string txt = GetInteractPrompt();
            float w = Mathf.Clamp(txt.Length * 9.5f + 36f, 230f, 380f);
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 34f), txt, _promptStyle);
        }
    }

    internal sealed class Map1CSealEnergyArc : MonoBehaviour
    {
        private Vector3 _start;
        private Vector3 _end;
        private Vector3 _ctrl;
        private float _t;
        private const float Duration = 0.72f;

        public void Launch(Vector3 start, Vector3 end)
        {
            _start = start;
            _end = end;
            Vector3 mid = (start + end) * 0.5f;
            float arcSide = start.x < 0.5f ? -2.4f : 2.4f;
            _ctrl = mid + new Vector3(arcSide, 2.2f, 0f);
            _t = 0f;
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_t / Duration);
            float e = u * u * (3f - 2f * u);
            float omt = 1f - e;
            transform.position = (omt * omt) * _start + (2f * omt * e) * _ctrl + (e * e) * _end;
            float sc = Mathf.Lerp(0.85f, 0.35f, e);
            transform.localScale = new Vector3(sc, sc, 1f);
            if (u >= 1f) Destroy(gameObject, 0.25f);
        }
    }
}
