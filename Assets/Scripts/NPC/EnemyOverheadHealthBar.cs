using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Crisp world-space pixel-art health bar floating above regular enemies' heads.
    /// - Dark iron frame + recessed track + smooth delayed white-gold damage trail + vibrant crimson fill
    /// - Auto-hides while spawning, dead, or at 100% HP out of combat; reveals immediately on aggro or damage
    /// - Compensates parent scale so squash/stretch recoil never distorts the health bar!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyOverheadHealthBar : MonoBehaviour
    {
        private const float BarWidthUnits = 0.84f;
        private const float BarHeightUnits = 0.125f;
        private const float InnerWidthUnits = 0.78f;
        private const float InnerHeightUnits = 0.075f;

        private static Sprite _whitePixelSprite;

        private RpgEnemyController _enemy;
        private Transform _barRoot;
        private SpriteRenderer _frameSr;
        private SpriteRenderer _trackSr;
        private SpriteRenderer _trailSr;
        private SpriteRenderer _fillSr;
        private SpriteRenderer _shineSr;

        private float _heightOffset = 0.86f;
        private float _currentFill = 1f;
        private float _trailFill = 1f;
        private float _trailHoldTimer;
        private float _visibleAlpha;
        private bool _built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _whitePixelSprite = null;
        }

        private static Sprite WhitePixel
        {
            get
            {
                if (_whitePixelSprite == null)
                {
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                    tex.Apply(false, true);
                    _whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f, 0, SpriteMeshType.FullRect);
                }
                return _whitePixelSprite;
            }
        }

        public void Initialize(RpgEnemyController enemy, float heightOffset)
        {
            _enemy = enemy;
            _heightOffset = Mathf.Max(0.45f, heightOffset);
            if (!_built) BuildVisuals();
            ResetFull();
        }

        public void ResetFull()
        {
            _currentFill = 1f;
            _trailFill = 1f;
            _trailHoldTimer = 0f;
            _visibleAlpha = 0f;
            ApplyBarLayout(0f);
        }

        public void NotifyDamaged(float newRatio)
        {
            float clamped = Mathf.Clamp01(newRatio);
            if (clamped < _currentFill)
            {
                _trailHoldTimer = 0.16f;
            }
            _currentFill = clamped;
            if (_trailFill < _currentFill) _trailFill = _currentFill;
        }

        private void BuildVisuals()
        {
            _built = true;
            GameObject rootGo = new GameObject("_OverheadHPBar");
            rootGo.transform.SetParent(transform, false);
            _barRoot = rootGo.transform;

            Material mat = EnemyVfxFactory.UnlitSpriteMaterial;
            Sprite sp = WhitePixel;

            _frameSr = CreateLayer(_barRoot, "Frame", sp, mat, 18, new Color(0.08f, 0.06f, 0.12f, 1f));
            _frameSr.transform.localScale = new Vector3(BarWidthUnits, BarHeightUnits, 1f);

            _trackSr = CreateLayer(_barRoot, "Track", sp, mat, 19, new Color(0.20f, 0.11f, 0.15f, 1f));
            _trackSr.transform.localScale = new Vector3(InnerWidthUnits, InnerHeightUnits, 1f);

            _trailSr = CreateLayer(_barRoot, "DamageTrail", sp, mat, 20, new Color(1.0f, 0.90f, 0.62f, 1f));
            _fillSr = CreateLayer(_barRoot, "HpFill", sp, mat, 21, new Color(0.88f, 0.22f, 0.28f, 1f));
            _shineSr = CreateLayer(_barRoot, "TopHighlight", sp, mat, 22, new Color(1.0f, 0.68f, 0.68f, 0.45f));

            rootGo.SetActive(false);
        }

        private static SpriteRenderer CreateLayer(Transform parent, string name, Sprite sp, Material mat, int order, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = "AtmosphereFX";
            sr.sortingOrder = order;
            sr.color = color;
            return sr;
        }

        private void LateUpdate()
        {
            if (!_built || _barRoot == null || _enemy == null) return;

            bool shouldShow = !_enemy.IsBoss && !_enemy.IsDead && !_enemy.IsSpawning &&
                              (_enemy.CurrentHp < _enemy.MaxHp || _enemy.IsInCombat);

            float targetAlpha = shouldShow ? 1f : 0f;
            float dt = Time.unscaledDeltaTime;
            _visibleAlpha = Mathf.MoveTowards(_visibleAlpha, targetAlpha, dt * (shouldShow ? 8.5f : 4.5f));

            if (_visibleAlpha <= 0.01f)
            {
                if (_barRoot.gameObject.activeSelf) _barRoot.gameObject.SetActive(false);
                return;
            }

            if (!_barRoot.gameObject.activeSelf) _barRoot.gameObject.SetActive(true);

            float ratio = _enemy.MaxHp > 0 ? Mathf.Clamp01((float)_enemy.CurrentHp / _enemy.MaxHp) : 0f;
            if (ratio < _currentFill - 0.001f)
            {
                _trailHoldTimer = 0.16f;
            }
            _currentFill = ratio;

            if (_trailHoldTimer > 0f)
            {
                _trailHoldTimer -= dt;
            }
            else if (_trailFill > _currentFill)
            {
                _trailFill = Mathf.MoveTowards(_trailFill, _currentFill, dt * 1.45f);
            }
            else
            {
                _trailFill = _currentFill;
            }

            // Counteract parent recoil/squash scale so overhead bar stays rock-steady & crisp!
            Vector3 ps = transform.lossyScale;
            float invX = Mathf.Abs(ps.x) > 0.01f ? 1f / ps.x : 1f;
            float invY = Mathf.Abs(ps.y) > 0.01f ? 1f / ps.y : 1f;
            _barRoot.localPosition = new Vector3(0f, _heightOffset * invY, 0f);
            _barRoot.localScale = new Vector3(Mathf.Abs(invX), Mathf.Abs(invY), 1f);

            ApplyBarLayout(_visibleAlpha);
        }

        private void ApplyBarLayout(float alpha)
        {
            if (_frameSr == null) return;

            SetAlpha(_frameSr, alpha * 0.94f);
            SetAlpha(_trackSr, alpha * 0.92f);
            SetAlpha(_trailSr, alpha * 0.92f);

            // Shift crimson toward fiery orange-red at low HP for urgent readability
            Color hpCol = Color.Lerp(new Color(0.98f, 0.34f, 0.16f, 1f), new Color(0.86f, 0.18f, 0.26f, 1f), _currentFill);
            hpCol.a = alpha;
            _fillSr.color = hpCol;

            SetAlpha(_shineSr, alpha * 0.42f);

            float leftEdge = -InnerWidthUnits * 0.5f;

            float trailW = InnerWidthUnits * Mathf.Clamp01(_trailFill);
            _trailSr.transform.localPosition = new Vector3(leftEdge + trailW * 0.5f, 0f, 0f);
            _trailSr.transform.localScale = new Vector3(trailW, InnerHeightUnits, 1f);

            float fillW = InnerWidthUnits * Mathf.Clamp01(_currentFill);
            _fillSr.transform.localPosition = new Vector3(leftEdge + fillW * 0.5f, 0f, 0f);
            _fillSr.transform.localScale = new Vector3(fillW, InnerHeightUnits, 1f);

            _shineSr.transform.localPosition = new Vector3(leftEdge + fillW * 0.5f, InnerHeightUnits * 0.26f, 0f);
            _shineSr.transform.localScale = new Vector3(fillW, InnerHeightUnits * 0.30f, 1f);
        }

        private static void SetAlpha(SpriteRenderer sr, float a)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }
}
