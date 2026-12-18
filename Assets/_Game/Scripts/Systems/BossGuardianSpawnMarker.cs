using UnityEngine;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Marker tai vi tri chan tuong Thu Ve Tha Hoa tren Map 1C (Map1C_TempleGate),
    /// giu tham chieu truc tiep toi Boss_Guardian (inactive) va 3 trang thai tuong cho cutscene thuc tinh.
    /// </summary>
    public class BossGuardianSpawnMarker : MonoBehaviour
    {
        [Header("Boss Instance (Inactive By Default)")]
        public GameObject bossGuardianInstance;

        [Header("Statue Awakening Swap States")]
        public GameObject dormantStatueObject;
        public GameObject awakeningStatueObject;
        public GameObject emptyPedestalObject;
    }
}
