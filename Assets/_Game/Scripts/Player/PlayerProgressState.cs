using System;
using UnityEngine;

namespace ThungLungVanMoc.Player
{
    public interface IPlayerInteractable
    {
        bool CanInteract(ArenPlayerController player);
        string GetInteractPrompt();
        void Interact(ArenPlayerController player);
    }

    /// <summary>
    /// Luu trang thai tien trinh choi xuyen suot cac Scene (khong mat khi chuyen map 1A <-> 1B <-> 1C <-> 1D).
    /// Khoa kiem mac dinh (HasSword = false) khi bat dau o Lang Moc Khe, chi mo khoa khi rut kiem o Den Kiem Co (Map 1B).
    /// </summary>
    public sealed class PlayerProgressState : MonoBehaviour
    {
        private static PlayerProgressState _instance;

        public static PlayerProgressState Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject host = new GameObject("[PlayerProgressState]");
                    _instance = host.AddComponent<PlayerProgressState>();
                    DontDestroyOnLoad(host);
                }
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        public bool HasSword { get; private set; }
        public Sprite UnlockedWeaponSprite { get; private set; }
        public Sprite UnlockedSlashFxSprite { get; private set; }
        public string PendingSpawnMarker { get; set; }
        public int CurrentHp { get; private set; } = 100;
        public int MaxHp { get; private set; } = 100;
        public int DefeatedMonsters { get; private set; }

        public event Action OnSwordAcquired;
        public event Action OnStatsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateOnDomainReload()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void AcquireAncientSword(Sprite weaponSprite, Sprite slashFxSprite = null)
        {
            bool changed = !HasSword;
            HasSword = true;
            if (weaponSprite != null) UnlockedWeaponSprite = weaponSprite;
            if (slashFxSprite != null) UnlockedSlashFxSprite = slashFxSprite;

            if (changed)
            {
                Debug.Log("[PlayerProgressState] Aren da nhan duoc Kiem Co! Mo khoa chien dau & model cam kiem.");
            }
            OnSwordAcquired?.Invoke();
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0) return;
            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            OnStatsChanged?.Invoke();
        }

        public void HealFull()
        {
            CurrentHp = MaxHp;
            OnStatsChanged?.Invoke();
        }

        public void RegisterMonsterDefeated()
        {
            DefeatedMonsters++;
            OnStatsChanged?.Invoke();
        }
    }
}
