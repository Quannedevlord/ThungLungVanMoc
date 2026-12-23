using UnityEngine;

/// <summary>
/// Hybrid Socket Equipment Controller cho Aren (Chuan 96x96 PPU = 32, 48 Frames / 15 Tags, Pivot X=0.5, Y=19/96 tai chan).
/// - Shadow / Body / Armor / Overlay / Boots: dong bo 48 frame pixel-crisp (0..47).
/// - Hat: 3 sprite (Down, Side, Up) trong aren_hats_3dir_96x96.png (cung Pivot X=0.5, Y=19/96), neo theo HeadOffset.
/// - Weapon: 1 sprite dung thang (Pivot X=0.5, Y=0.25) neo vao HandOffset.
/// </summary>
public class ArenHybridEquipment : MonoBehaviour
{
    [System.Serializable]
    public struct FrameSocket
    {
        public int dirIndex;       // 0 = Down, 1 = Side, 2 = Up
        public Vector2 headOffset; // Offset cho Hat (PPU = 32, cung Pivot chan 0.5, 19/96)
        public Vector2 handOffset; // Offset cho Weapon (PPU = 32, tu Pivot chan -> cam kiem)
        public float weaponAngleZ; // Goc xoay kiem quanh truc Z
        public bool weaponBehind;  // True khi quay lung hoac vung tay sau nguoi
        public bool showSlashFx;   // True o frame chem

        public FrameSocket(int d, float hx, float hy, float wx, float wy, float ang, bool behind, bool slash)
        {
            dirIndex = d;
            headOffset = new Vector2(hx, hy);
            handOffset = new Vector2(wx, wy);
            weaponAngleZ = ang;
            weaponBehind = behind;
            showSlashFx = slash;
        }
    }

    [Header("Slot Renderers")]
    public SpriteRenderer shadowSR;
    public SpriteRenderer bodySR;
    public SpriteRenderer hairSR;
    public SpriteRenderer bootsSR;
    public SpriteRenderer armorSR;
    public SpriteRenderer holySealOverlaySR;
    public SpriteRenderer hatSR;
    public SpriteRenderer weaponSR;
    public SpriteRenderer slashFxSR;

    [Header("Frame-based Sprites (48 sprites: 0..47)")]
    public Sprite[] shadowFrames48;
    public Sprite[] bodyFrames48;
    public Sprite[] hairFrames48;
    public Sprite[] bootsFrames48;
    public Sprite[] armorFrames48;
    public Sprite[] holySealOverlayFrames48;

    [Header("3-Dir Hat Sprites [0:Down, 1:Side, 2:Up]")]
    public Sprite[] equippedHat3Dir;
    public bool hideHairWithHat;

    [Header("Single-Sprite Weapon (1 sprite duy nhat, Pivot 0.5, 0.25)")]
    public Sprite equippedWeaponSprite;
    public Sprite equippedSlashFxSprite;

    public static readonly FrameSocket[] Sockets = new FrameSocket[]
    {
        new FrameSocket(0, +0.00000f, +0.00000f, +0.34375f, +0.56250f, -212.0f, false, false), // 00: idle_down_0
        new FrameSocket(0, +0.00000f, +0.03125f, +0.34375f, +0.59375f, -209.0f, false, false), // 01: idle_down_1
        new FrameSocket(0, +0.00000f, -0.03125f, +0.34375f, +0.53125f, -215.0f, false, false), // 02: idle_down_2
        new FrameSocket(0, +0.00000f, +0.00000f, +0.37500f, +0.56250f, -214.0f, false, false), // 03: idle_down_3
        new FrameSocket(1, +0.00000f, +0.00000f, +0.12500f, +0.56250f, -68.0f, false, false), // 04: idle_side_0
        new FrameSocket(1, +0.00000f, +0.03125f, +0.12500f, +0.59375f, -64.0f, false, false), // 05: idle_side_1
        new FrameSocket(1, +0.00000f, -0.03125f, +0.12500f, +0.53125f, -71.0f, false, false), // 06: idle_side_2
        new FrameSocket(1, +0.00000f, +0.00000f, +0.15625f, +0.56250f, -66.0f, false, false), // 07: idle_side_3
        new FrameSocket(2, +0.00000f, +0.00000f, +0.34375f, +0.56250f, +35.0f, true, false), // 08: idle_up_0
        new FrameSocket(2, +0.00000f, +0.03125f, +0.34375f, +0.59375f, +31.0f, true, false), // 09: idle_up_1
        new FrameSocket(2, +0.00000f, -0.03125f, +0.34375f, +0.53125f, +38.0f, true, false), // 10: idle_up_2
        new FrameSocket(2, +0.00000f, +0.00000f, +0.37500f, +0.56250f, +33.0f, true, false), // 11: idle_up_3
        new FrameSocket(0, +0.00000f, +0.00000f, +0.34375f, +0.62500f, -208.0f, false, false), // 12: walk_down_0
        new FrameSocket(0, +0.00000f, +0.03125f, +0.34375f, +0.59375f, -211.0f, false, false), // 13: walk_down_1
        new FrameSocket(0, +0.00000f, +0.00000f, +0.34375f, +0.53125f, -214.0f, false, false), // 14: walk_down_2
        new FrameSocket(0, +0.00000f, +0.03125f, +0.34375f, +0.59375f, -217.0f, false, false), // 15: walk_down_3
        new FrameSocket(1, +0.03125f, +0.00000f, +0.06250f, +0.56250f, -245.0f, false, false), // 16: walk_side_0
        new FrameSocket(1, +0.03125f, +0.03125f, +0.15625f, +0.59375f, -250.0f, false, false), // 17: walk_side_1
        new FrameSocket(1, +0.03125f, +0.00000f, +0.25000f, +0.56250f, -245.0f, false, false), // 18: walk_side_2
        new FrameSocket(1, +0.03125f, +0.03125f, +0.15625f, +0.59375f, -250.0f, false, false), // 19: walk_side_3
        new FrameSocket(2, +0.00000f, +0.00000f, +0.34375f, +0.62500f, +35.0f, true, false), // 20: walk_up_0
        new FrameSocket(2, +0.00000f, +0.03125f, +0.34375f, +0.59375f, +35.0f, true, false), // 21: walk_up_1
        new FrameSocket(2, +0.00000f, +0.00000f, +0.34375f, +0.53125f, +35.0f, true, false), // 22: walk_up_2
        new FrameSocket(2, +0.00000f, +0.03125f, +0.34375f, +0.59375f, +35.0f, true, false), // 23: walk_up_3
        new FrameSocket(0, +0.00000f, +0.03125f, +0.37500f, +0.65625f, -35.0f, true, false), // 24: attack_down_0
        new FrameSocket(0, -0.03125f, -0.03125f, +0.28125f, +0.50000f, -205.0f, false, true), // 25: attack_down_1
        new FrameSocket(0, -0.03125f, -0.03125f, +0.25000f, +0.50000f, -242.0f, false, true), // 26: attack_down_2
        new FrameSocket(0, +0.00000f, +0.00000f, +0.31250f, +0.56250f, -222.0f, false, false), // 27: attack_down_3
        new FrameSocket(1, -0.06250f, +0.00000f, +0.00000f, +0.65625f, +45.0f, true, false), // 28: attack_side_0
        new FrameSocket(1, +0.12500f, -0.03125f, +0.37500f, +0.56250f, -95.0f, false, true), // 29: attack_side_1
        new FrameSocket(1, +0.09375f, -0.03125f, +0.31250f, +0.50000f, -125.0f, false, true), // 30: attack_side_2
        new FrameSocket(1, +0.03125f, +0.00000f, +0.18750f, +0.53125f, -80.0f, false, false), // 31: attack_side_3
        new FrameSocket(2, +0.00000f, +0.00000f, +0.40625f, +0.56250f, -125.0f, true, false), // 32: attack_up_0
        new FrameSocket(2, +0.00000f, +0.03125f, +0.37500f, +0.71875f, -15.0f, true, true), // 33: attack_up_1
        new FrameSocket(2, +0.00000f, +0.03125f, +0.28125f, +0.68750f, +35.0f, true, true), // 34: attack_up_2
        new FrameSocket(2, +0.00000f, +0.00000f, +0.34375f, +0.59375f, +20.0f, true, false), // 35: attack_up_3
        new FrameSocket(0, +0.00000f, -0.03125f, +0.37500f, +0.62500f, -15.0f, true, false), // 36: dash_down_0
        new FrameSocket(0, +0.00000f, -0.06250f, +0.37500f, +0.56250f, -22.0f, true, false), // 37: dash_down_1
        new FrameSocket(1, +0.12500f, -0.03125f, +0.15625f, +0.53125f, -255.0f, false, false), // 38: dash_side_0
        new FrameSocket(1, +0.15625f, -0.03125f, +0.15625f, +0.56250f, -262.0f, false, false), // 39: dash_side_1
        new FrameSocket(2, +0.00000f, +0.06250f, +0.37500f, +0.59375f, +52.0f, true, false), // 40: dash_up_0
        new FrameSocket(2, +0.00000f, +0.09375f, +0.37500f, +0.59375f, +58.0f, true, false), // 41: dash_up_1
        new FrameSocket(0, +0.00000f, -0.03125f, -0.09375f, +0.62500f, -55.0f, false, false), // 42: parry_down_0
        new FrameSocket(0, +0.00000f, +0.00000f, -0.09375f, +0.65625f, -55.0f, false, false), // 43: parry_down_1
        new FrameSocket(1, +0.03125f, -0.03125f, +0.28125f, +0.62500f, -12.0f, false, false), // 44: parry_side_0
        new FrameSocket(1, +0.03125f, +0.00000f, +0.28125f, +0.65625f, -12.0f, false, false), // 45: parry_side_1
        new FrameSocket(2, +0.00000f, -0.03125f, +0.37500f, +0.87500f, +25.0f, true, false), // 46: parry_up_0
        new FrameSocket(2, +0.00000f, +0.00000f, +0.37500f, +0.90625f, +25.0f, true, false), // 47: parry_up_1
    };

    /// <summary>Goi moi khi frame (0..47) hoac huong nhin thay doi.</summary>
    public void ApplyFrame(int frameIdx, bool flipX)
    {
        if (frameIdx < 0 || frameIdx >= Sockets.Length) return;
        FrameSocket s = Sockets[frameIdx];

        if (shadowSR && shadowFrames48 != null && frameIdx < shadowFrames48.Length)
        {
            shadowSR.sprite = shadowFrames48[frameIdx];
            shadowSR.flipX = flipX;
        }

        if (bodySR && bodyFrames48 != null && frameIdx < bodyFrames48.Length)
        {
            bodySR.sprite = bodyFrames48[frameIdx];
            bodySR.flipX = flipX;
        }

        bool hasHat = equippedHat3Dir != null && s.dirIndex < equippedHat3Dir.Length && equippedHat3Dir[s.dirIndex] != null;
        bool showHair = !(hideHairWithHat && hasHat);
        if (hairSR)
        {
            hairSR.enabled = showHair;
            if (showHair && hairFrames48 != null && frameIdx < hairFrames48.Length)
            {
                hairSR.sprite = hairFrames48[frameIdx];
                hairSR.flipX = flipX;
            }
        }

        if (bootsSR && bootsFrames48 != null && frameIdx < bootsFrames48.Length)
        {
            bootsSR.sprite = bootsFrames48[frameIdx];
            bootsSR.flipX = flipX;
        }

        if (armorSR && armorFrames48 != null && frameIdx < armorFrames48.Length)
        {
            armorSR.sprite = armorFrames48[frameIdx];
            armorSR.flipX = flipX;
        }

        if (holySealOverlaySR)
        {
            bool hasOverlay = holySealOverlayFrames48 != null && frameIdx < holySealOverlayFrames48.Length && holySealOverlayFrames48[frameIdx] != null;
            holySealOverlaySR.enabled = hasOverlay;
            if (hasOverlay)
            {
                holySealOverlaySR.sprite = holySealOverlayFrames48[frameIdx];
                holySealOverlaySR.flipX = flipX;
            }
        }

        if (hatSR)
        {
            hatSR.enabled = hasHat;
            if (hasHat)
            {
                hatSR.sprite = equippedHat3Dir[s.dirIndex];
                hatSR.flipX = flipX;
                hatSR.transform.localPosition = new Vector3(flipX ? -s.headOffset.x : s.headOffset.x, s.headOffset.y, 0f);
            }
        }

        if (weaponSR)
        {
            weaponSR.enabled = equippedWeaponSprite != null;
            if (equippedWeaponSprite != null)
            {
                weaponSR.sprite = equippedWeaponSprite;
                weaponSR.sortingOrder = s.weaponBehind ? 1 : 7;
                float hx = flipX ? -s.handOffset.x : s.handOffset.x;
                float ang = flipX ? -s.weaponAngleZ : s.weaponAngleZ;
                weaponSR.transform.localPosition = new Vector3(hx, s.handOffset.y, 0f);
                weaponSR.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }
        }

        if (slashFxSR)
        {
            slashFxSR.enabled = s.showSlashFx && equippedSlashFxSprite != null;
            if (slashFxSR.enabled)
            {
                slashFxSR.sprite = equippedSlashFxSprite;
                slashFxSR.flipX = flipX;
            }
        }
    }
}
