using UnityEngine;

namespace ThungLungVanMoc.Systems.MiniBoss
{
    public enum ShadowFangAnimState
    {
        Idle = 0,
        Run = 1,
        BiteClaw = 2,
        Pounce = 3,
        MistDash = 4,
        FangWave = 5,
        Howl = 6,
        Hurt = 7,
        Death = 8
    }

    /// <summary>
    /// Visual &amp; animation driver for Chiến Lang Hắc Sương:
    /// - 3-direction idle/run (Front / Right+flipX / Back)
    /// - Right/flipX action sheets (Bite&Claw, Pounce, Mist Dash, Fang Wave, Howl)
    /// - 8-frame hurt/fall/dissolve death animation
    /// - Lazy-init MaterialPropertyBlock hit-flash &amp; Phase 2 dorsal violet glow pulse
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShadowFangVisuals : MonoBehaviour
    {
        private SpriteRenderer _bodySr;
        private SpriteRenderer _shadowSr;
        private SpriteRenderer _p2AuraSr;
        private ShadowFangAssetLibrary _lib;
        private MaterialPropertyBlock _mpb;

        private ShadowFangAnimState _state = ShadowFangAnimState.Idle;
        private Vector2 _facing = Vector2.down;
        private float _animTime;
        private float _hitFlashTimer;
        private bool _phase2Glow;
        private float _alpha = 1f;
        private bool _overrideFrame;
        private Sprite _forcedSprite;

        public void Initialize(ShadowFangAssetLibrary lib, SpriteRenderer bodySr, SpriteRenderer shadowSr, SpriteRenderer p2AuraSr)
        {
            _lib = lib;
            _bodySr = bodySr;
            _shadowSr = shadowSr;
            _p2AuraSr = p2AuraSr;
            if (_bodySr != null && _lib != null && _lib.idleFront4 != null && _lib.idleFront4.Length > 0)
            {
                _bodySr.sprite = _lib.idleFront4[0];
            }
        }

        public void SetFacing(Vector2 dir)
        {
            if (dir.sqrMagnitude > 0.001f) _facing = dir.normalized;
        }

        public void SetState(ShadowFangAnimState next, bool restartTimer = true)
        {
            _overrideFrame = false;
            if (_state != next || restartTimer)
            {
                _state = next;
                _animTime = 0f;
            }
        }

        public void SetForcedFrame(Sprite sp, bool flipX)
        {
            _overrideFrame = true;
            _forcedSprite = sp;
            if (_bodySr != null && sp != null)
            {
                _bodySr.sprite = sp;
                _bodySr.flipX = flipX;
            }
        }

        public void SetPhase2Glow(bool enabled) => _phase2Glow = enabled;
        public void SetAlpha(float a)
        {
            _alpha = Mathf.Clamp01(a);
            if (_bodySr != null)
            {
                Color c = _bodySr.color;
                c.a = _alpha;
                _bodySr.color = c;
            }
            if (_shadowSr != null)
            {
                Color sc = _shadowSr.color;
                sc.a = 0.55f * _alpha;
                _shadowSr.color = sc;
            }
        }
        public void TriggerHitFlash(float dur = 0.09f) => _hitFlashTimer = Mathf.Max(_hitFlashTimer, dur);

        public void Tick(float dt, float tempoMult = 1f)
        {
            if (_bodySr == null || _lib == null) return;

            _animTime += dt * Mathf.Max(0.5f, tempoMult);
            if (_hitFlashTimer > 0f) _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);

            bool flipX = false;
            if (!_overrideFrame)
            {
                Sprite chosen = ResolveFrame(out flipX);
                if (chosen != null) _bodySr.sprite = chosen;
                _bodySr.flipX = flipX;
            }

            // Soft tint for hit-flash & Phase 2 dorsal violet surge
            Color col = new Color(1f, 1f, 1f, _alpha);
            if (_hitFlashTimer > 0f)
            {
                col = new Color(1.0f, 0.85f, 0.96f, _alpha);
            }
            else if (_phase2Glow)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
                col = Color.Lerp(new Color(0.95f, 0.88f, 1.0f, _alpha), new Color(1.0f, 0.78f, 1.0f, _alpha), p);
            }
            _bodySr.color = col;

            if (_p2AuraSr != null)
            {
                if (_phase2Glow && _state != ShadowFangAnimState.Death)
                {
                    float pulse = 0.24f + 0.14f * Mathf.Sin(Time.time * 5.2f);
                    _p2AuraSr.enabled = true;
                    _p2AuraSr.color = new Color(0.68f, 0.30f, 0.98f, pulse * _alpha);
                }
                else
                {
                    _p2AuraSr.enabled = false;
                }
            }

            if (_shadowSr != null)
            {
                float sc = _state == ShadowFangAnimState.Pounce ? 0.86f : 1.0f;
                _shadowSr.transform.localScale = new Vector3(1.55f * sc, 0.55f * sc, 1f);
                _shadowSr.color = new Color(0.08f, 0.04f, 0.14f, 0.55f * _alpha);
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _bodySr.GetPropertyBlock(_mpb);
            _mpb.SetFloat("_HitFlash", _hitFlashTimer > 0f ? 1f : 0f);
            _bodySr.SetPropertyBlock(_mpb);
        }

        private Sprite ResolveFrame(out bool flipX)
        {
            flipX = false;
            bool sideDominant = Mathf.Abs(_facing.x) >= Mathf.Abs(_facing.y) * 0.72f;
            if (_state == ShadowFangAnimState.Idle)
            {
                Sprite[] arr;
                if (sideDominant) { arr = _lib.idleRight4; flipX = _facing.x < 0f; }
                else if (_facing.y > 0f) { arr = _lib.idleBack4; }
                else { arr = _lib.idleFront4; }
                return PickLoop(arr, 6.0f);
            }
            if (_state == ShadowFangAnimState.Run)
            {
                Sprite[] arr;
                if (sideDominant) { arr = _lib.runRight6; flipX = _facing.x < 0f; }
                else if (_facing.y > 0f) { arr = _lib.runBack6; }
                else { arr = _lib.runFront6; }
                return PickLoop(arr, 11.0f);
            }

            flipX = _facing.x < -0.05f;
            switch (_state)
            {
                case ShadowFangAnimState.BiteClaw: return PickClamped(_lib.biteClaw6, 11.5f);
                case ShadowFangAnimState.Pounce:   return PickClamped(_lib.pounce6, 10.0f);
                case ShadowFangAnimState.MistDash: return PickClamped(_lib.mistDash6, 12.0f);
                case ShadowFangAnimState.FangWave: return PickClamped(_lib.fangWave6, 11.0f);
                case ShadowFangAnimState.Howl:     return PickClamped(_lib.howl6, 7.5f);
                case ShadowFangAnimState.Hurt:     return PickClamped(_lib.hurtFall4, 9.0f);
                case ShadowFangAnimState.Death:
                {
                    // Plays fall (hurtFall4 indices 2..3) then dissolve4 (0..3)
                    int idx = Mathf.FloorToInt(_animTime * 6.0f);
                    if (idx < 2 && _lib.hurtFall4 != null && _lib.hurtFall4.Length >= 4)
                        return _lib.hurtFall4[2 + idx];
                    int dIdx = Mathf.Clamp(idx - 2, 0, (_lib.dissolve4 != null ? _lib.dissolve4.Length - 1 : 0));
                    return (_lib.dissolve4 != null && _lib.dissolve4.Length > 0) ? _lib.dissolve4[dIdx] : null;
                }
                default: return null;
            }
        }

        private Sprite PickLoop(Sprite[] arr, float fps)
        {
            if (arr == null || arr.Length == 0) return null;
            int idx = Mathf.FloorToInt(_animTime * fps) % arr.Length;
            return arr[idx];
        }

        private Sprite PickClamped(Sprite[] arr, float fps)
        {
            if (arr == null || arr.Length == 0) return null;
            int idx = Mathf.Clamp(Mathf.FloorToInt(_animTime * fps), 0, arr.Length - 1);
            return arr[idx];
        }
    }
}
