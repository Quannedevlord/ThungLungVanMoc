using ThungLungVanMoc.Player;
using ThungLungVanMoc.UI;
using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Interactive Village Well secret on Map1A_MocKhe ((0.0, -0.55)):
    /// - [E] "Thả 5 Vàng ước nguyện" once when !villageWellSecretClaimed (grants 1x Trà Mộc Khê or +45g + 45g wish payout + windmill clue!).
    /// - Subsequent interactions display cozy flavor text without draining extra gold.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillageWellInteractable : MonoBehaviour, IPlayerInteractable
    {
        private static AudioSource _sfxSource;
        private static AudioClip _splashClip;
        private static Material _bubbleMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sfxSource = null;
            _splashClip = null;
            _bubbleMat = null;
        }

        public bool CanInteract(ArenPlayerController player) =>
            player != null && !player.IsDead &&
            !EscMenuHud.IsMenuOpen && !DialogueBoxHud.IsDialogueOpen &&
            !SaveSlotMenuHud.IsMenuOpen && !Map1AEconomyHud.IsOpen && !IntroCutsceneController.IsPlaying;

        public string GetInteractPrompt()
        {
            bool claimed = PlayerProgressState.HasInstance && PlayerProgressState.Instance.VillageWellSecretClaimed;
            return claimed ? "[E] Nhìn xuống giếng" : "[E] Thả 5 Vàng ước nguyện";
        }

        public void Interact(ArenPlayerController player)
        {
            if (!CanInteract(player)) return;
            PlayerProgressState s = PlayerProgressState.Instance;

            if (s.VillageWellSecretClaimed)
            {
                DialogueBoxHud.Show(new DialogueSession
                {
                    speakerName = "Giếng Đá Cổ Mộc Khê",
                    speakerTitle = "Quảng Trường Làng",
                    lines = new[]
                    {
                        "Mặt nước dưới đáy giếng vẫn trong vắt phản chiếu bầu trời thung lũng. Đồng xu ước nguyện của cậu đang lấp lánh yên bình dưới đáy đá."
                    }
                });
                return;
            }

            if (s.Gold < 5)
            {
                GameAudioManager.Instance?.PlayUiSfx(UiSfxId.Error);
                EscMenuHud.ShowToast("Cần ít nhất 5 Vàng để thả đồng xu ước nguyện!", 2.2f);
                return;
            }

            s.TrySpendGold(5);
            s.MarkVillageWellSecretClaimed();
            PlayWishSplash();
            SpawnWishBubbles(transform.position + new Vector3(0f, 0.45f, 0f));

            // Reward payout: +45 Vàng wish echo + 1 Trà Mộc Khê (or +45 Vàng extra if Food cap is reached!)
            int goldPayout = 45;
            ItemDefinitionSO teaDef = ItemDatabaseSO.GetItemStatic("con_moc_khe_tea");
            bool grantedTea = false;
            if (teaDef != null && s.GetItemCount("con_moc_khe_tea") < s.GetMaxCarryLimit(teaDef))
            {
                s.AddItem("con_moc_khe_tea", 1);
                grantedTea = true;
            }
            else
            {
                goldPayout += 45;
            }
            s.AddGold(goldPayout);

            if (SaveSystem.HasSlot(SaveSystem.ActiveSlotIndex))
            {
                SaveSystem.SaveToSlot(SaveSystem.ActiveSlotIndex, s, "Map1A_MocKhe", "Làng Mộc Khê");
            }

            string rewardMsg = grantedTea
                ? $"+{goldPayout} Vàng · +1 Trà Mộc Khê! \"Nghe tiếng gió thì thầm quanh Cối Xay Gió phía Tây...\""
                : $"+{goldPayout} Vàng (Túi đồ đầy)! \"Nghe tiếng gió thì thầm quanh Cối Xay Gió phía Tây...\"";
            EscMenuHud.ShowToast(rewardMsg, 4.2f);
        }

        private static void SpawnWishBubbles(Vector3 pos)
        {
            GameObject fxGo = new GameObject("WellWishBubblesFX");
            fxGo.transform.position = pos;
            ParticleSystem ps = fxGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.56f, 0.94f, 1.0f, 1f),
                new Color(1.0f, 0.92f, 0.56f, 1f));
            main.maxParticles = 20;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 12, 16) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.25f;

            // Unity 6 rule: ALL 9 velocity axes on TwoConstants!
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
            vel.y = new ParticleSystem.MinMaxCurve(0.55f, 1.45f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetY = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalOffsetZ = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystemRenderer psr = fxGo.GetComponent<ParticleSystemRenderer>();
            psr.sortingLayerName = "Props_High";
            psr.sortingOrder = 6;
            if (_bubbleMat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader != null) _bubbleMat = new Material(shader);
            }
            if (_bubbleMat != null) psr.sharedMaterial = _bubbleMat;

            ps.Play();
            Destroy(fxGo, 1.4f);
        }

        private static void PlayWishSplash()
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlayWorldSfx(WorldSfxId.WellWish, 0.92f, 0.98f, 1.02f);
                return;
            }
            if (_sfxSource == null)
            {
                GameObject go = new GameObject("[WellWishAudio]");
                DontDestroyOnLoad(go);
                _sfxSource = go.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }
            if (_splashClip == null)
            {
                const int sr = 22050;
                int n = Mathf.RoundToInt(sr * 0.45f);
                float[] data = new float[n];
                System.Random rng = new System.Random(77);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / sr;
                    float plop = Mathf.Sin(2f * Mathf.PI * (320f + t * 880f) * t) * Mathf.Exp(-Mathf.Abs(t - 0.05f) * 32f);
                    float shimmer = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * Mathf.Exp(-Mathf.Max(0f, t - 0.14f) * 7f) * (t >= 0.14f ? 0.6f : 0f);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 16f) * 0.18f;
                    data[i] = Mathf.Clamp((plop * 0.45f + shimmer * 0.35f + noise), -0.9f, 0.9f);
                }
                _splashClip = AudioClip.Create("well_wish_splash", n, 1, sr, false);
                _splashClip.SetData(data, 0);
            }
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_splashClip, 0.72f);
        }
    }
}

