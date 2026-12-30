using System.Collections.Generic;
using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThungLungVanMoc.Systems
{
    public enum WorldLootKind
    {
        GoldCoin = 0,
        Item = 1
    }

    /// <summary>
    /// Physical world pickup matching PickupOrb's visual scale, sorting layers, bounce feel &amp; magnet pull:
    /// - Pop/arc/bounce scatter (~0.4-1.0u) with Physics2D obstacle clamping so drops never trap inside walls/water.
    /// - ~0.28s spawn grace before smooth magnet pull inside ~2.6u toward Aren.
    /// - Gold coins apply active BonusGoldGainPercent (e.g., Trà Mộc Khê +10%) at pickup.
    /// - Guaranteed auto-collect sweep on scene exit for Boss Relic / uncollected loot so nothing is ever lost.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldLootPickup : MonoBehaviour
    {
        private const float MagnetRadius = 2.60f;
        private const float PickupRadius = 0.48f;
        private const float SpawnGraceSeconds = 0.28f;
        private const float PopDuration = 0.16f;

        private static readonly List<WorldLootPickup> _activePickups = new List<WorldLootPickup>();
        private static Sprite _shadowSprite;
        private static Sprite _haloSprite;
        private static AudioSource _chimeSource;
        private static AudioClip _coinChimeClip;
        private static AudioClip _itemChimeClip;
        private static float _lastChimeTime;
        private static int _chimeStreak;
        private static bool _sceneHooked;

        private WorldLootKind _kind;
        private string _itemId;
        private int _amount = 1;
        private bool _applyGoldBonus = true;
        private bool _guaranteedAutoCollectOnExit;

        private SpriteRenderer _sr;
        private SpriteRenderer _shadowSr;
        private SpriteRenderer _haloSr;

        private Vector3 _basePos;
        private Vector3 _hopStart;
        private Vector3 _hopTarget;
        private float _hopElapsed;
        private float _hopDuration;
        private float _graceTimer;
        private float _bobPhase;
        private float _currentSpeed;
        private bool _collected;
        private bool _grantedOnExit;
        private float _popElapsed;
        private float _shadowBaseLocalY = -0.22f;
        private Vector3 _baseScale = Vector3.one;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activePickups.Clear();
            _shadowSprite = null;
            _haloSprite = null;
            _chimeSource = null;
            _coinChimeClip = null;
            _itemChimeClip = null;
            _lastChimeTime = -10f;
            _chimeStreak = 0;
            _sceneHooked = false;
        }

        private static void EnsureSceneHook()
        {
            if (_sceneHooked) return;
            _sceneHooked = true;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private static void HandleSceneUnloaded(Scene scene)
        {
            CollectAllGuaranteedPickupsImmediately();
            if (PlayerProgressState.HasInstance && PlayerProgressState.Instance.BossMap1DDefeated && !PlayerProgressState.Instance.BossMap1DCoreGranted)
            {
                PlayerProgressState.Instance.EnsureBossMap1DCoreCatchupIfMissing();
            }
        }

        public static void CollectAllGuaranteedPickupsImmediately()
        {
            for (int i = _activePickups.Count - 1; i >= 0; i--)
            {
                WorldLootPickup p = _activePickups[i];
                if (p == null || p._collected || p._grantedOnExit) continue;
                if (p._guaranteedAutoCollectOnExit)
                {
                    p._grantedOnExit = true;
                    p.GrantRewardImmediate(showToast: true, playAudio: false);
                    p._collected = true;
                }
            }
        }

        public static void CollectAllActiveLootImmediately()
        {
            for (int i = _activePickups.Count - 1; i >= 0; i--)
            {
                WorldLootPickup p = _activePickups[i];
                if (p == null || p._collected || p._grantedOnExit) continue;
                p._grantedOnExit = true;
                p.GrantRewardImmediate(showToast: true, playAudio: false);
                p._collected = true;
            }
        }

        public static WorldLootPickup SpawnGoldCoin(Vector3 origin, int goldValue, bool applyGoldBonus = true, bool autoCollectOnExit = false)
        {
            if (goldValue <= 0) return null;
            EnsureSceneHook();
            EnsureSharedAssets();

            ItemDatabaseSO db = ItemDatabaseSO.Instance;
            Sprite coinSp = db != null ? db.goldCoinIcon : null;
            GameObject go = new GameObject($"WorldLoot_Gold_{goldValue}");
            go.transform.position = origin;

            WorldLootPickup pickup = go.AddComponent<WorldLootPickup>();
            pickup.Initialize(WorldLootKind.GoldCoin, string.Empty, goldValue, coinSp, ItemRarity.Relic, applyGoldBonus, autoCollectOnExit, targetWorldDiameter: 0.30f);
            return pickup;
        }

        public static WorldLootPickup SpawnItem(Vector3 origin, string itemId, int quantity = 1, bool autoCollectOnExit = false)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return null;
            EnsureSceneHook();
            EnsureSharedAssets();

            ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(itemId);
            Sprite iconSp = def != null ? def.icon : null;
            ItemRarity rarity = def != null ? def.rarity : ItemRarity.Common;
            bool isRelic = rarity == ItemRarity.Relic;

            GameObject go = new GameObject($"WorldLoot_{itemId}");
            go.transform.position = origin;

            // Matched directly to PickupOrb EXP orb world size (~0.36u bounds / ~0.30u visible diamond):
            // Gold = 0.30u (~0.85x-1.0x), normal items = 0.38u (~1.05x-1.15x), Relic = 0.46u (~1.28x-1.35x)
            float targetDiam = isRelic ? 0.46f : 0.38f;
            WorldLootPickup pickup = go.AddComponent<WorldLootPickup>();
            pickup.Initialize(WorldLootKind.Item, itemId, quantity, iconSp, rarity, applyGoldBonus: false, autoCollectOnExit || isRelic, targetWorldDiameter: targetDiam);
            return pickup;
        }

        public static void SpawnGoldShower(Vector3 origin, int totalGold, int coinCount, bool applyGoldBonus = true, bool autoCollectOnExit = false)
        {
            if (totalGold <= 0) return;
            int n = Mathf.Clamp(coinCount, 1, Mathf.Min(totalGold, 8));
            int perCoin = totalGold / n;
            int remainder = totalGold % n;
            for (int i = 0; i < n; i++)
            {
                int val = perCoin + (i < remainder ? 1 : 0);
                SpawnGoldCoin(origin, val, applyGoldBonus, autoCollectOnExit);
            }
        }

        private void Initialize(
            WorldLootKind kind, string itemId, int amount, Sprite sprite,
            ItemRarity rarity, bool applyGoldBonus, bool autoCollectOnExit, float targetWorldDiameter)
        {
            _kind = kind;
            _itemId = itemId;
            _amount = Mathf.Max(1, amount);
            _applyGoldBonus = applyGoldBonus;
            _guaranteedAutoCollectOnExit = autoCollectOnExit;

            _activePickups.Add(this);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 2;

            // Normalize scale dynamically from sprite.bounds.size so ALL resolutions render at compact EXP-orb scale!
            float maxBound = (sprite != null) ? Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) : 1f;
            float scale = targetWorldDiameter / Mathf.Max(0.01f, maxBound);

            // Proportional compact grounded contact shadow oval right under item
            GameObject shGo = new GameObject("LootShadow");
            shGo.transform.SetParent(transform, false);
            float shadowLocalOffY = (-targetWorldDiameter * 0.56f) / Mathf.Max(0.01f, scale);
            _shadowBaseLocalY = shadowLocalOffY;
            shGo.transform.localPosition = new Vector3(0f, shadowLocalOffY, 0f);
            _shadowSr = shGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = _shadowSprite;
            _shadowSr.color = new Color(1f, 1f, 1f, 0.50f);
            _shadowSr.sortingLayerName = "GroundDetail";
            _shadowSr.sortingOrder = 3;
            float shadowBaseW = _shadowSprite != null ? _shadowSprite.bounds.size.x : 0.375f;
            shGo.transform.localScale = Vector3.one * ((targetWorldDiameter * 0.68f / Mathf.Max(0.01f, shadowBaseW)) / Mathf.Max(0.01f, scale));

            // Compact subtle rarity halo (<= 1.45x item sprite, never sprawling!)
            GameObject haloGo = new GameObject("LootHalo");
            haloGo.transform.SetParent(transform, false);
            haloGo.transform.localPosition = Vector3.zero;
            _haloSr = haloGo.AddComponent<SpriteRenderer>();
            _haloSr.sprite = _haloSprite;
            _haloSr.sortingLayerName = "Props_High";
            _haloSr.sortingOrder = 1;
            _haloSr.color = kind == WorldLootKind.GoldCoin
                ? new Color(0.98f, 0.84f, 0.34f, 0.36f)
                : GetHaloColor(rarity);
            float haloMult = rarity == ItemRarity.Relic ? 1.48f : 1.38f;
            float haloBaseW = _haloSprite != null ? _haloSprite.bounds.size.x : 0.75f;
            haloGo.transform.localScale = Vector3.one * ((targetWorldDiameter * haloMult / Mathf.Max(0.01f, haloBaseW)) / Mathf.Max(0.01f, scale));

            // Tighter scatter target matching compact scale (with Physics2D obstacle clamping)
            _hopStart = transform.position + new Vector3(0f, 0.18f, 0f);
            _hopTarget = FindSafeScatterTarget(_hopStart, Random.Range(0.36f, 0.72f));
            _basePos = _hopStart;
            _hopElapsed = 0f;
            _hopDuration = Random.Range(0.26f, 0.36f);
            _graceTimer = SpawnGraceSeconds;
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
            _baseScale = Vector3.one * scale;
            transform.localScale = _baseScale;
            transform.position = _hopStart;
        }

        private static Vector3 FindSafeScatterTarget(Vector3 start, float desiredDist)
        {
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float a = baseAngle + attempt * (Mathf.PI * 0.25f);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.72f).normalized;
                Vector2 candidate = (Vector2)start + dir * desiredDist;

                RaycastHit2D hit = Physics2D.Raycast(start, dir, desiredDist + 0.16f);
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider.GetComponentInParent<ArenPlayerController>() == null && hit.collider.GetComponentInParent<RpgEnemyController>() == null)
                {
                    float safeDist = Mathf.Max(0.10f, hit.distance - 0.22f);
                    candidate = (Vector2)start + dir * safeDist;
                }

                Collider2D overlap = Physics2D.OverlapCircle(candidate, 0.16f);
                if (overlap == null || overlap.isTrigger || overlap.GetComponentInParent<ArenPlayerController>() != null || overlap.GetComponentInParent<RpgEnemyController>() != null)
                {
                    return new Vector3(candidate.x, candidate.y, start.z);
                }
            }
            return start;
        }

        private void OnDestroy()
        {
            _activePickups.Remove(this);
            if (!_collected && !_grantedOnExit && _guaranteedAutoCollectOnExit && Application.isPlaying)
            {
                _grantedOnExit = true;
                GrantRewardImmediate(showToast: true, playAudio: false);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_collected)
            {
                _popElapsed += dt;
                float t = Mathf.Clamp01(_popElapsed / PopDuration);
                float popScale = Mathf.Lerp(1.0f, 1.55f, t);
                transform.localScale = _baseScale * popScale;
                if (_sr != null) { Color c = _sr.color; c.a = 1f - t; _sr.color = c; }
                if (_haloSr != null) { Color hc = _haloSr.color; hc.a *= (1f - t); _haloSr.color = hc; }
                if (_shadowSr != null) { Color sc = _shadowSr.color; sc.a = 0.56f * (1f - t); _shadowSr.color = sc; }
                if (t >= 1f) Destroy(gameObject);
                return;
            }

            if (_hopElapsed < _hopDuration)
            {
                _hopElapsed += dt;
                float t = Mathf.Clamp01(_hopElapsed / _hopDuration);
                float ease = 1f - (1f - t) * (1f - t);
                _basePos = Vector3.Lerp(_hopStart, _hopTarget, ease);
                float arcHeight = 4f * t * (1f - t) * (_kind == WorldLootKind.GoldCoin ? 0.38f : 0.46f);
                // Crisp little secondary bounce near landing
                if (t > 0.72f)
                {
                    float bt = (t - 0.72f) / 0.28f;
                    arcHeight += Mathf.Sin(bt * Mathf.PI) * 0.08f;
                }
                transform.position = _basePos + new Vector3(0f, arcHeight, 0f);
                if (_shadowSr != null)
                {
                    float invS = 1f / Mathf.Max(0.01f, _baseScale.y);
                    _shadowSr.transform.localPosition = new Vector3(0f, _shadowBaseLocalY - arcHeight * invS, 0f);
                }
                return;
            }

            _bobPhase += dt * 4.6f;
            float bobOffset = Mathf.Sin(_bobPhase) * 0.04f;

            // Gentle shimmer pulse on Gold coin & Relic halo
            if (_haloSr != null)
            {
                float pulse = 0.80f + 0.22f * Mathf.Sin(_bobPhase * 1.3f);
                Color hc = _haloSr.color;
                hc.a = (_kind == WorldLootKind.GoldCoin ? 0.36f : 0.44f) * pulse;
                _haloSr.color = hc;
            }

            if (_graceTimer > 0f)
            {
                _graceTimer -= dt;
                transform.position = _basePos + new Vector3(0f, bobOffset, 0f);
                if (_shadowSr != null)
                    _shadowSr.transform.localPosition = new Vector3(0f, _shadowBaseLocalY - bobOffset / Mathf.Max(0.01f, _baseScale.y), 0f);
                return;
            }

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector3 playerTarget = player.transform.position + new Vector3(0f, 0.28f, 0f);
                float dist = Vector2.Distance(_basePos, playerTarget);
                if (dist <= PickupRadius)
                {
                    Collect();
                    return;
                }

                if (dist <= MagnetRadius)
                {
                    float pull = 1f - Mathf.Clamp01(dist / MagnetRadius);
                    _currentSpeed = Mathf.MoveTowards(_currentSpeed, Mathf.Lerp(4.8f, 10.6f, pull), 30f * dt);
                    _basePos = Vector3.MoveTowards(_basePos, playerTarget, _currentSpeed * dt);
                }
                else
                {
                    _currentSpeed = 0f;
                }
            }

            transform.position = _basePos + new Vector3(0f, bobOffset, 0f);
            if (_shadowSr != null)
                _shadowSr.transform.localPosition = new Vector3(0f, _shadowBaseLocalY - bobOffset / Mathf.Max(0.01f, _baseScale.y), 0f);
        }

        private void Collect()
        {
            _collected = true;
            _popElapsed = 0f;
            _grantedOnExit = true;
            GrantRewardImmediate(showToast: true, playAudio: true);
        }

        private void GrantRewardImmediate(bool showToast, bool playAudio)
        {
            if (!PlayerProgressState.HasInstance) return;
            PlayerProgressState stats = PlayerProgressState.Instance;

            if (_kind == WorldLootKind.GoldCoin)
            {
                float mult = _applyGoldBonus ? (1f + Mathf.Max(0f, stats.BonusGoldGainPercent)) : 1f;
                int finalGold = Mathf.Max(1, Mathf.RoundToInt(_amount * mult));
                stats.AddGold(finalGold);
                if (showToast) EscMenuHud.ShowLootToast($"+{finalGold} Vàng", 2.2f);
                if (playAudio) PlayChime(isCoin: true);
            }
            else
            {
                int added = stats.AddItem(_itemId, _amount);
                if (added > 0 && showToast)
                {
                    ItemDefinitionSO def = ItemDatabaseSO.GetItemStatic(_itemId);
                    string label = def != null ? def.displayName : _itemId;
                    EscMenuHud.ShowLootToast($"+{added} {label}", def != null && def.rarity == ItemRarity.Relic ? 4.0f : 2.6f);
                }
                if (playAudio) PlayChime(isCoin: false);
            }
        }

        private static void PlayChime(bool isCoin)
        {
            float now = Time.unscaledTime;
            if (now - _lastChimeTime < 0.055f) return; // Voice/cooldown cap
            if (now - _lastChimeTime > 0.65f) _chimeStreak = 0;
            else _chimeStreak = Mathf.Min(_chimeStreak + 1, 7);
            _lastChimeTime = now;

            if (GameAudioManager.Instance != null)
            {
                float p = isCoin ? (0.98f + _chimeStreak * 0.055f) : 0.86f;
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.CoinClink, isCoin ? 0.62f : 0.70f, p, p + 0.03f);
                return;
            }

            if (_chimeSource == null)
            {
                GameObject sfxGo = new GameObject("[WorldLootChime]");
                DontDestroyOnLoad(sfxGo);
                _chimeSource = sfxGo.AddComponent<AudioSource>();
                _chimeSource.playOnAwake = false;
                _chimeSource.spatialBlend = 0f;
            }

            float sfxVol = GameAudioManager.Instance != null
                ? GameAudioManager.Instance.MasterVolume * GameAudioManager.Instance.SfxVolume
                : 0.7f;
            _chimeSource.pitch = isCoin ? (1.0f + _chimeStreak * 0.065f) : 1.0f;
            _chimeSource.PlayOneShot(isCoin ? _coinChimeClip : _itemChimeClip, Mathf.Clamp01(sfxVol * 0.28f));
        }

        private static Color GetHaloColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => new Color(0.42f, 0.77f, 0.61f, 0.44f), // #6CC49B
            ItemRarity.Rare => new Color(0.66f, 0.39f, 0.91f, 0.50f),     // #A864E8
            ItemRarity.Relic => new Color(0.95f, 0.79f, 0.42f, 0.66f),    // #F2CA6B
            _ => new Color(0.98f, 0.94f, 0.80f, 0.34f)                    // Warm cream
        };

        private static void EnsureSharedAssets()
        {
            if (_shadowSprite == null)
            {
                const int w = 12, h = 6;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x - 5.5f) / 5.2f;
                        float dy = (y - 2.5f) / 2.2f;
                        tex.SetPixel(x, y, (dx * dx + dy * dy <= 1f) ? new Color(0.06f, 0.04f, 0.03f, 0.65f) : Color.clear);
                    }
                tex.Apply();
                _shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            }

            if (_haloSprite == null)
            {
                const int s = 24;
                Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x - (s - 1) * 0.5f) / (s * 0.5f);
                        float dy = (y - (s - 1) * 0.5f) / (s * 0.5f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                tex.Apply();
                _haloSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            }

            if (_coinChimeClip == null) _coinChimeClip = BuildSynthChime(980f, 1380f, 0.11f);
            if (_itemChimeClip == null) _itemChimeClip = BuildSynthChime(660f, 990f, 0.16f);
        }

        private static AudioClip BuildSynthChime(float f0, float f1, float duration)
        {
            const int sr = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float u = (float)i / samples;
                float freq = u < 0.35f ? f0 : f1;
                float env = Mathf.Clamp01(u * 25f) * Mathf.Exp(-u * 6.5f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            }
            AudioClip clip = AudioClip.Create($"LootChime_{Mathf.RoundToInt(f0)}", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
