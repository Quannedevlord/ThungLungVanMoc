using UnityEngine;

namespace ThungLungVanMoc.UI
{
    /// <summary>
    /// Tuy chon theme sprite cho giao dien ARPG (go hat de / giay da co / vien dong vang).
    /// Khi dat file PNG ve tay vao Assets/Sprites/UI/, tao asset trong Assets/_Game/Resources/UiThemeConfig.asset
    /// qua menu Create -> ThungLungVanMoc -> UI Theme Config va keo tha sprite vao cac o ben duoi.
    /// Neu chua gan sprite (hoac chua tao asset), UI tu dong dung bo texture pixel-art go/parchment fallback sach se.
    /// </summary>
    [CreateAssetMenu(fileName = "UiThemeConfig", menuName = "ThungLungVanMoc/UI Theme Config")]
    public sealed class UiThemeConfig : ScriptableObject
    {
        public const string ResourcesPath = "UiThemeConfig";

        [Header("Panel Frames (Optional 9-Slice Sprites)")]
        public Sprite woodPanelFrame;
        public Sprite parchmentBoxFrame;
        public Sprite ribbonHeaderFrame;
        public Sprite slotFrame;
        public Sprite tabCircleNormal;
        public Sprite tabCircleActive;

        [Header("Top Tab Icons (6 Tabs)")]
        public Sprite iconCharacter;
        public Sprite iconSkills;
        public Sprite iconInventory;
        public Sprite iconQuests;
        public Sprite iconWorldMap;
        public Sprite iconSystem;

        [Header("Skill Sub-Tab Icons")]
        public Sprite iconActiveSkillTab;
        public Sprite iconPassiveTalentTab;

        [Header("Illustrated World Map & Pins")]
        public Sprite worldMapSprite;
        public Sprite checkpointLockedIcon;
        public Sprite checkpointUnlockedIcon;
        public Sprite playerMarkerIcon;

        public static UiThemeConfig LoadOptional()
        {
            return Resources.Load<UiThemeConfig>(ResourcesPath);
        }
    }
}
