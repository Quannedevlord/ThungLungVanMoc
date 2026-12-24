using ThungLungVanMoc.Player;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    public enum PickupOrbType
    {
        Hp,
        Exp
    }

    /// <summary>
    /// Hat vat pham nhat duoc (HP Orb / EXP Orb) roi ra khi tieu diet quai vat.
    /// - Tao sprite pixel-art 12x12 bang Texture2D luc runtime (FilterMode.Point, khong tao file rac trong Assets/).
    /// - Hut nam cham ve phia Aren trong pham vi ~2.0f don vi, co nhip nhay khi roi va hieu ung pop khi nhat.
    /// - Ton tai trong Scene hien tai (khong DontDestroyOnLoad) de tu don sach khi reload scene / chuyen map.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PickupOrb : MonoBehaviour
    {
        private const float MagnetRadius = 2.0f;
        private const float PickupRadius = 0.42f;
        private const float PopDuration = 0.14f;

        private static Sprite _cachedHpSprite;
        private static Sprite _cachedExpSprite;
        private static Sprite _cachedShadowSprite;

        private PickupOrbType _type;
        private int _expValue;
        private SpriteRenderer _sr;
        private SpriteRenderer _shadowSr;

        private Vector3 _basePos;
        private Vector3 _hopStart;
        private Vector3 _hopTarget;
        private float _hopElapsed;
        private float _hopDuration;
        private float _bobPhase;
        private float _currentSpeed;
        private bool _collected;
        private float _popElapsed;
        private Vector3 _baseScale = Vector3.one;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCachedSprites()
        {
            _cachedHpSprite = null;
            _cachedExpSprite = null;
            _cachedShadowSprite = null;
        }

        public static PickupOrb Spawn(PickupOrbType type, Vector3 worldPos, int expValue = 0)
        {
            EnsureSprites();

            GameObject go = new GameObject(type == PickupOrbType.Hp ? "PickupOrb_HP" : "PickupOrb_EXP");
            go.transform.position = worldPos;

            PickupOrb orb = go.AddComponent<PickupOrb>();
            orb.Initialize(type, worldPos, expValue);
            return orb;
        }

        private void Initialize(PickupOrbType type, Vector3 worldPos, int expValue)
        {
            _type = type;
            _expValue = Mathf.Max(0, expValue);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = type == PickupOrbType.Hp ? _cachedHpSprite : _cachedExpSprite;
            _sr.sortingLayerName = "Props_High";
            _sr.sortingOrder = 2;

            // Grounded pixel contact shadow underneath orb
            GameObject shGo = new GameObject("OrbShadow");
            shGo.transform.SetParent(transform, false);
            shGo.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            _shadowSr = shGo.AddComponent<SpriteRenderer>();
            _shadowSr.sprite = _cachedShadowSprite;
            _shadowSr.color = new Color(1f, 1f, 1f, 0.52f);
            _shadowSr.sortingLayerName = "GroundDetail";
            _shadowSr.sortingOrder = 3;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(0.42f, 0.85f);
            _hopStart = worldPos + new Vector3(0f, 0.20f, 0f);
            _hopTarget = _hopStart + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist * 0.65f, 0f);
            _basePos = _hopStart;
            _hopElapsed = 0f;
            _hopDuration = Random.Range(0.28f, 0.38f);
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
            _baseScale = type == PickupOrbType.Hp ? Vector3.one * 1.05f : Vector3.one * 0.96f;
            transform.localScale = _baseScale;
            transform.position = _hopStart;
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
                if (_sr != null)
                {
                    Color c = _sr.color;
                    c.a = 1f - t;
                    _sr.color = c;
                }
                if (_shadowSr != null)
                {
                    Color sc = _shadowSr.color;
                    sc.a = 0.52f * (1f - t);
                    _shadowSr.color = sc;
                }
                if (t >= 1f) Destroy(gameObject);
                return;
            }

            if (_hopElapsed < _hopDuration)
            {
                _hopElapsed += dt;
                float t = Mathf.Clamp01(_hopElapsed / _hopDuration);
                float ease = 1f - (1f - t) * (1f - t);
                _basePos = Vector3.Lerp(_hopStart, _hopTarget, ease);
                float hopHeight = 4f * t * (1f - t) * 0.52f;
                transform.position = _basePos + new Vector3(0f, hopHeight, 0f);
                if (_shadowSr != null)
                    _shadowSr.transform.localPosition = new Vector3(0f, -0.18f - hopHeight, 0f);
                return;
            }

            _bobPhase += dt * 4.5f;
            float bobOffset = Mathf.Sin(_bobPhase) * 0.06f;

            ArenPlayerController player = ArenPlayerController.Instance;
            if (player != null && !player.IsDead)
            {
                Vector3 playerTarget = player.transform.position + new Vector3(0f, 0.28f, 0f);
                Vector3 toPlayer = playerTarget - _basePos;
                float dist = toPlayer.magnitude;

                if (dist <= PickupRadius)
                {
                    Collect();
                    return;
                }

                if (dist <= MagnetRadius)
                {
                    float pullFactor = 1f - Mathf.Clamp01(dist / MagnetRadius);
                    _currentSpeed = Mathf.MoveTowards(_currentSpeed, Mathf.Lerp(4.2f, 9.5f, pullFactor), 26f * dt);
                    _basePos = Vector3.MoveTowards(_basePos, playerTarget, _currentSpeed * dt);
                }
                else
                {
                    _currentSpeed = 0f;
                }
            }

            transform.position = _basePos + new Vector3(0f, bobOffset, 0f);
            if (_shadowSr != null)
                _shadowSr.transform.localPosition = new Vector3(0f, -0.18f - bobOffset, 0f);
        }

        private void Collect()
        {
            _collected = true;
            _popElapsed = 0f;

            PlayerProgressState stats = PlayerProgressState.Instance;
            if (_type == PickupOrbType.Hp)
            {
                int healAmount = Mathf.Max(1, Mathf.RoundToInt(stats.MaxHP * Random.Range(0.18f, 0.22f) * (1f + stats.BonusHealMultiplier)));
                stats.Heal(healAmount);
            }
            else
            {
                // When at MaxLevel, play the clean pickup pop and destroy without exceeding cap
                if (!stats.IsMaxLevel && _expValue > 0)
                {
                    stats.AddExp(_expValue);
                }
            }
        }

        private static void EnsureSprites()
        {
            if (_cachedHpSprite == null) _cachedHpSprite = BuildHpOrbSprite();
            if (_cachedExpSprite == null) _cachedExpSprite = BuildExpOrbSprite();
            if (_cachedShadowSprite == null) _cachedShadowSprite = BuildShadowSprite();
        }

        private static Sprite BuildHpOrbSprite()
        {
            const int s = 12;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear   = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(36, 18, 28, 255);
            Color32 deep    = new Color32(158, 28, 46, 255);
            Color32 mid     = new Color32(226, 56, 70, 255);
            Color32 bright  = new Color32(252, 118, 122, 255);
            Color32 spec    = new Color32(255, 228, 222, 255);

            // 12x12 crisp crimson heart-crystal orb
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - 5.5f;
                    float dy = y - 5.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 4.6f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (d > 3.55f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (x >= 3 && x <= 5 && y >= 6 && y <= 8 && (x != 5 || y != 6))
                    {
                        tex.SetPixel(x, y, (x == 4 && y == 7) ? spec : bright);
                    }
                    else if (dy - dx * 0.35f < -1.1f)
                    {
                        tex.SetPixel(x, y, deep);
                    }
                    else
                    {
                        tex.SetPixel(x, y, mid);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite BuildExpOrbSprite()
        {
            const int s = 12;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear   = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(18, 32, 46, 255);
            Color32 deep    = new Color32(34, 136, 178, 255);
            Color32 mid     = new Color32(72, 214, 240, 255);
            Color32 gold    = new Color32(252, 224, 118, 255);
            Color32 core    = new Color32(255, 252, 232, 255);

            // 12x12 crisp cyan-gold spirit diamond orb
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float manhattan = Mathf.Abs(x - 5.5f) + Mathf.Abs(y - 5.5f);
                    if (manhattan > 5.2f)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (manhattan > 4.0f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (manhattan <= 1.4f)
                    {
                        tex.SetPixel(x, y, core);
                    }
                    else if (manhattan <= 2.4f)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                    else if (y < x)
                    {
                        tex.SetPixel(x, y, deep);
                    }
                    else
                    {
                        tex.SetPixel(x, y, mid);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite BuildShadowSprite()
        {
            const int w = 10, h = 5;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 sh = new Color32(18, 16, 26, 200);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - 4.5f) / 4.4f;
                    float ny = (y - 2.0f) / 1.9f;
                    tex.SetPixel(x, y, (nx * nx + ny * ny <= 1f) ? sh : clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
