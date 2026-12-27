"""
Offline 24-frame Boss v2 Unified Sprite Sheet Processor (strictly outside Assets/).
Reads the 6 cohesive 1024x1024 2x2 sheets from Docs/boss/ (originals untouched; ignores boss_p1_walk_a.png),
performs surgical watermark cleanup & inpainting on BR cells, clean #00FF00 chroma key + edge despill,
uniform helmet-to-boot height normalization (141px matching boss_dormant_statue.png),
and locks EVERY frame's torso/helm center to x=128 (pivot.x=0.5000) and boot baseline to y=190 (pivot.y=0.08654)
on a shared 256x208 RGBA canvas exported to Assets/Sprites/Boss/Map1D/Sheets/.
"""
import os
import math
import numpy as np
from PIL import Image

SRC_DIR = os.path.join("Docs", "boss")
OUT_DIR = os.path.join("Assets", "Sprites", "Boss", "Map1D", "Sheets")
os.makedirs(OUT_DIR, exist_ok=True)

CANVAS_W = 256
CANVAS_H = 208
TARGET_STANDING_H = 141.0  # Matches boss_dormant_statue.png (141px @ 64 PPU) 1-to-1
TORSO_TARGET_X = 128.0     # Exact center -> pivot.x = 0.5000
BOOT_BASELINE_Y = 190.0    # 18px above bottom -> pivot.y = 18/208 = 0.086538

# 6 source sheets & output filename prefixes (ignoring Docs/boss/boss_p1_walk_a.png!)
SHEETS = [
    ("p1_walk",      "boss_p1_walk_sheet.png",   "p1_front"),
    ("p1_attack",    "boss_p1_attack_sheet.png", "p1_front"),
    ("p1_walk_back", "boss_p1_walk_back.png",    "p1_back"),
    ("p2_walk",      "boss_p2_walk_sheet.png",   "p2_front"),
    ("p2_attack",    "boss_p2_attack_sheet.png", "p2_front"),
    ("p2_walk_back", "boss_p2_walk_back.png",    "p2_back"),
]

# Calibrated upright helmet-to-boot height (in 512x512 cell pixels) for uniform per-sheet scaling
# Preserves intentional crouches, wide squats, lunges, and KneelSlam height drops naturally!
SHEET_UPRIGHT_HEIGHT = {
    "p1_walk":      457.0,
    "p1_attack":    459.0,
    "p1_walk_back": 452.0,
    "p2_walk":      456.0,
    "p2_attack":    388.0,  # Knight drawn ~15% smaller in 512px cell to fit overhead scythe arc
    "p2_walk_back": 448.0,
}

# Exact hand-verified torso/helm center X (in 512x512 cell coordinates) per cell
# Ensures 0px horizontal jitter on walk cycles, attacks, back-walk, and horizontal flipX!
CELL_TORSO_X_FALLBACK = {
    "p1_walk":      [264.0, 266.0, 266.0, 267.0],
    "p1_attack":    [264.0, 265.0, 267.0, 276.0],
    "p1_walk_back": [258.0, 258.0, 258.0, 258.0],
    "p2_walk":      [246.0, 248.0, 246.0, 248.0],
    "p2_attack":    [276.0, 252.0, 282.0, 262.0],
    "p2_walk_back": [234.0, 235.0, 231.5, 233.0],
}


def compute_green_bg_mask(rgb_int, extra_pale_green_roi=None):
    R = rgb_int[:, :, 0]
    G = rgb_int[:, :, 1]
    B = rgb_int[:, :, 2]
    mx = np.maximum(R, B)
    # Primary pure #00FF00 chroma green detector
    bg = (G > 125) & ((G - mx) > 44)
    # Catch softer anti-aliased bright green fringe next to pure green
    bg |= (G > 160) & ((G - mx) > 30) & (R < 150) & (B < 150)

    # Targeted pale-green Gemini diamond removal ONLY inside specified BR green-gap ROI
    if extra_pale_green_roi is not None:
        x0, y0, x1, y1 = extra_pale_green_roi
        sub_R = R[y0:y1, x0:x1]
        sub_G = G[y0:y1, x0:x1]
        sub_B = B[y0:y1, x0:x1]
        sub_mx = np.maximum(sub_R, sub_B)
        # Pale mint/white-tinted green diamond on green background has G clearly dominant & high brightness
        pale_diamond = (sub_G > 115) & ((sub_G - sub_mx) > 12) & ((sub_G - sub_R) > 10)
        bg[y0:y1, x0:x1] |= pale_diamond

    return bg


def inpaint_cloak_diamond_p2_attack_br(cell_rgb):
    """
    Surgical inpaint for boss_p2_attack_sheet.png BR (KneelSlam):
    Restores the faint grey-white Gemini 4-point diamond sitting directly on the
    lower-right dark purple cloak hem (x=355..406, y=375..448) using clean neighboring
    dark-plum cloak tones (#2E173D / #4D245C / #140A24) with zero holes or grey patches.
    """
    arr = cell_rgb.astype(np.int16).copy()
    x0, y0, x1, y1 = 352, 370, 434, 452
    sub = arr[y0:y1, x0:x1]
    R, G, B = sub[:, :, 0], sub[:, :, 1], sub[:, :, 2]
    mx = np.maximum(np.maximum(R, G), B)
    mn = np.minimum(np.minimum(R, G), B)
    lum = (R + G + B) / 3.0
    sat = mx - mn
    is_green = (G > 120) & ((G - np.maximum(R, B)) > 35)

    # Catch EVERY brightened pale-grey / lavender pixel of the 4-point Gemini diamond on the dark purple cloak hem
    diamond = (~is_green) & (lum > 66) & (sat < 72) & (G > 52) & ((B - G) < 42)
    # Keep focused around the lower-right cloak flap (center ~x=392, y=412 -> local 40, 42)
    yy, xx = np.mgrid[0:(y1 - y0), 0:(x1 - x0)]
    dist = np.abs(xx - 40) + np.abs(yy - 42)
    diamond &= (dist <= 44)

    count = int(diamond.sum())
    if count == 0:
        return cell_rgb, 0

    # Clean donor cloak pixels immediately surrounding the diamond (dark plum, non-green, non-diamond)
    clean_cloak = (~is_green) & (~diamond) & (lum >= 24) & (lum <= 88) & ((B + R) > G * 1.45)
    if clean_cloak.sum() < 20:
        fallback = np.array([58, 28, 76], dtype=np.float32)
    else:
        fallback = np.median(sub[clean_cloak], axis=0).astype(np.float32)

    ys, xs = np.where(diamond)
    out_sub = sub.astype(np.float32).copy()
    # Iterative radial neighborhood fill so shaded fold gradients stay seamless
    for py, px in zip(ys, xs):
        win = sub[max(0, py - 9):min(y1 - y0, py + 10), max(0, px - 9):min(x1 - x0, px + 10)]
        wmask = clean_cloak[max(0, py - 9):min(y1 - y0, py + 10), max(0, px - 9):min(x1 - x0, px + 10)]
        if wmask.sum() >= 6:
            # Blend 85% local clean plum median + 15% darkened original texture detail so folds stay crisp
            local_col = np.median(win[wmask], axis=0)
            orig_ratio = np.clip((sub[py, px].mean() - 95.0) / 110.0, 0.0, 1.0)
            out_sub[py, px] = local_col * (0.92 + 0.08 * (1.0 - orig_ratio))
        else:
            out_sub[py, px] = fallback

    arr[y0:y1, x0:x1] = np.clip(out_sub, 0, 255).astype(np.int16)
    return arr.astype(np.uint8), count


def inpaint_shield_sheen_p1_walk_br(cell_rgb):
    """
    Softly restores the faint light-grey diamond reflection on the lower-right tower shield
    edge of boss_p1_walk_sheet.png BR (x=378..432, y=380..448) if present, using neighboring
    slate shield pixels so no faint Gemini diamond lingers on the shield face.
    """
    arr = cell_rgb.astype(np.int16).copy()
    x0, y0, x1, y1 = 376, 384, 434, 448
    sub = arr[y0:y1, x0:x1]
    R, G, B = sub[:, :, 0], sub[:, :, 1], sub[:, :, 2]
    lum = (R + G + B) / 3.0
    is_green = (G > 120) & ((G - np.maximum(R, B)) > 35)
    # Exclude gold shield border (warm yellow-brown: R - B > 32) and bright cyan rune (B - R > 30)
    is_gold = (R - B) > 28
    is_cyan = (B - R) > 35

    # Faint diamond brightens dark slate shield face (normal slate lum ~65-95 -> lifted to >108)
    diamond = (~is_green) & (~is_gold) & (~is_cyan) & (lum > 108) & (lum < 195)
    yy, xx = np.mgrid[0:(y1 - y0), 0:(x1 - x0)]
    dist = np.abs(xx - 29) + np.abs(yy - 32)
    diamond &= (dist <= 28)

    count = int(diamond.sum())
    if count < 15:
        return cell_rgb, 0

    clean_slate = (~is_green) & (~is_gold) & (~is_cyan) & (~diamond) & (lum >= 50) & (lum <= 102)
    if clean_slate.sum() < 15:
        return cell_rgb, 0

    ys, xs = np.where(diamond)
    out_sub = sub.astype(np.float32).copy()
    fallback = np.median(sub[clean_slate], axis=0)
    for py, px in zip(ys, xs):
        win = sub[max(0, py - 10):min(y1 - y0, py + 11), max(0, px - 10):min(x1 - x0, px + 11)]
        wmask = clean_slate[max(0, py - 10):min(y1 - y0, py + 11), max(0, px - 10):min(x1 - x0, px + 11)]
        out_sub[py, px] = np.median(win[wmask], axis=0) if wmask.sum() >= 6 else fallback

    arr[y0:y1, x0:x1] = np.clip(out_sub, 0, 255).astype(np.int16)
    return arr.astype(np.uint8), count


def chroma_key_and_despill(cell_rgb, extra_pale_green_roi=None):
    rgb_i = cell_rgb.astype(np.int16)
    bg = compute_green_bg_mask(rgb_i, extra_pale_green_roi=extra_pale_green_roi)
    fg = ~bg

    # Remove tiny isolated 1-4px green/watermark dust specks floating far from main knight
    from collections import deque
    h, w = fg.shape
    # Quick morphological neighbor count to drop stray 1-2px detached flecks in green margin
    padded = np.pad(fg.astype(np.int8), 1, mode='constant')
    nbrs = (
        padded[:-2, :-2] + padded[:-2, 1:-1] + padded[:-2, 2:] +
        padded[1:-1, :-2] + padded[1:-1, 2:] +
        padded[2:, :-2] + padded[2:, 1:-1] + padded[2:, 2:]
    )
    fg &= (nbrs >= 2)

    # Dilate bg by 2px to locate silhouette boundary for mild green despill
    bg_f = ~fg
    pbg = np.pad(bg_f, 2, mode='constant', constant_values=True)
    near_bg = np.zeros_like(bg_f)
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            near_bg |= pbg[2 + dy:2 + dy + h, 2 + dx:2 + dx + w]

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    out_rgb = rgb_i.copy()

    # Mild edge despill ONLY on foreground pixels bordering green background (zero damage to cyan/gold/plum interior!)
    edge_fg = fg & near_bg
    R = out_rgb[:, :, 0]
    G = out_rgb[:, :, 1]
    B = out_rgb[:, :, 2]
    mx_rb = np.maximum(R, B)
    green_spill = edge_fg & (G > mx_rb + 6)
    # Clamp green channel cleanly to max(R, B) + 4 on dark outlines/edges so zero green halo survives
    out_rgb[:, :, 1] = np.where(green_spill, mx_rb + 4, G)
    # Slightly pull bright pale-green fringe pixels toward crisp dark outline if very bright green-tinted
    pale_fringe = edge_fg & (G > 105) & ((G - mx_rb) > 18)
    fg &= ~pale_fringe

    rgba[:, :, :3] = np.clip(out_rgb, 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.where(fg, 255, 0).astype(np.uint8)
    return rgba


def measure_boot_bottom(alpha_mask, key, idx, torso_x):
    h, w = alpha_mask.shape
    bx0 = max(0, int(torso_x) - 145)
    bx1 = min(w, int(torso_x) + 145)
    sub = (alpha_mask[:, bx0:bx1] > 128).copy()

    # Exclude downward weapon tips that dip slightly below boot soles on Slam / KneelSlam
    if key == "p1_attack" and idx == 3:
        lx0 = max(0, 248 - bx0)
        lx1 = min(bx1 - bx0, 315 - bx0)
        sub[460:, lx0:lx1] = False
    elif key == "p2_attack" and idx == 3:
        lx0 = max(0, 244 - bx0)
        lx1 = min(bx1 - bx0, 298 - bx0)
        sub[465:, lx0:lx1] = False

    ys = np.where(sub)[0]
    return float(ys.max()) if len(ys) else 490.0


def process_all_sheets():
    print(f"Exporting 24 unified Boss sprites to {OUT_DIR} ({CANVAS_W}x{CANVAS_H}, pivot=({TORSO_TARGET_X/CANVAS_W:.4f}, {(CANVAS_H-BOOT_BASELINE_Y)/CANVAS_H:.5f}))\n")

    for key, filename, kind in SHEETS:
        path = os.path.join(SRC_DIR, filename)
        im = Image.open(path).convert("RGB")
        if im.size != (1024, 1024):
            raise RuntimeError(f"Expected 1024x1024 for {filename}, got {im.size}")

        arr = np.array(im, dtype=np.uint8)
        scale = TARGET_STANDING_H / SHEET_UPRIGHT_HEIGHT[key]
        print(f"=== {key} ({filename}) | upright_h={SHEET_UPRIGHT_HEIGHT[key]:.0f}px -> scale={scale:.4f} ===")

        for idx, (r, c) in enumerate([(0, 0), (0, 1), (1, 0), (1, 1)]):
            cell_rgb = arr[r * 512:(r + 1) * 512, c * 512:(c + 1) * 512].copy()
            wm_note = ""

            # Targeted watermark cleanup on BR (idx == 3)
            extra_roi = None
            if idx == 3:
                if key == "p2_attack":
                    cell_rgb, n_fix = inpaint_cloak_diamond_p2_attack_br(cell_rgb)
                    wm_note = f" [inpainted {n_fix} cloak diamond px]"
                elif key == "p1_walk":
                    cell_rgb, n_fix = inpaint_shield_sheen_p1_walk_br(cell_rgb)
                    if n_fix > 0:
                        wm_note = f" [cleaned {n_fix} shield diamond sheen px]"
                elif key == "p2_walk":
                    extra_roi = (385, 385, 485, 480)
                    wm_note = " [removed BR pale-green diamond in margin]"
                elif key == "p1_walk_back":
                    extra_roi = (345, 345, 425, 435)
                    wm_note = " [removed BR pale-green diamond in cloak-halberd gap]"
                elif key == "p2_walk_back":
                    extra_roi = (348, 345, 430, 435)
                    wm_note = " [removed BR pale-green diamond outside cloak hem]"

            rgba = chroma_key_and_despill(cell_rgb, extra_pale_green_roi=extra_roi)
            alpha = rgba[:, :, 3]
            ys, xs = np.where(alpha > 128)
            if len(xs) == 0:
                raise RuntimeError(f"Empty foreground in {key}_{idx}")

            torso_x = CELL_TORSO_X_FALLBACK[key][idx]
            boot_y = measure_boot_bottom(alpha, key, idx, torso_x)

            # Crop tightly around foreground bbox before crisp Lanczos downscale
            x0, x1 = int(xs.min()), int(xs.max()) + 1
            y0, y1 = int(ys.min()), int(ys.max()) + 1
            crop_im = Image.fromarray(rgba[y0:y1, x0:x1], mode="RGBA")
            new_w = max(1, int(round((x1 - x0) * scale)))
            new_h = max(1, int(round((y1 - y0) * scale)))

            # Premultiplied-alpha Lanczos resize preserves crisp dark pixel outlines without white/green fringe
            c_arr = np.array(crop_im, dtype=np.float32)
            a_f = c_arr[:, :, 3:4] / 255.0
            premult = np.concatenate([c_arr[:, :, :3] * a_f, c_arr[:, :, 3:4]], axis=2)
            pm_im = Image.fromarray(np.clip(premult, 0, 255).astype(np.uint8), mode="RGBA")
            res_pm = np.array(pm_im.resize((new_w, new_h), Image.Resampling.LANCZOS), dtype=np.float32)

            # Unpremultiply & crisp-threshold alpha for sharp pixel-art silhouette
            res_a = res_pm[:, :, 3]
            solid = res_a >= 112.0
            out_crop = np.zeros((new_h, new_w, 4), dtype=np.uint8)
            safe_a = np.maximum(res_a, 1.0) / 255.0
            for ch in range(3):
                out_crop[:, :, ch] = np.where(solid, np.clip(res_pm[:, :, ch] / safe_a, 0, 255), 0).astype(np.uint8)
            out_crop[:, :, 3] = np.where(solid, 255, 0).astype(np.uint8)

            # Compute exact placement on shared 256x208 canvas locking torso_x -> 128 and boot_y -> 190
            local_torso_x = (torso_x - x0) * scale
            local_boot_y = (boot_y - y0) * scale
            paste_x = int(round(TORSO_TARGET_X - local_torso_x))
            paste_y = int(round(BOOT_BASELINE_Y - local_boot_y))

            canvas = np.zeros((CANVAS_H, CANVAS_W, 4), dtype=np.uint8)
            # Safe bounds check (should have generous margin on all 4 sides!)
            sx0 = max(0, -paste_x)
            sy0 = max(0, -paste_y)
            dx0 = max(0, paste_x)
            dy0 = max(0, paste_y)
            cw = min(new_w - sx0, CANVAS_W - dx0)
            ch_h = min(new_h - sy0, CANVAS_H - dy0)
            clipped = (sx0 > 0 or sy0 > 0 or dx0 + cw > CANVAS_W or dy0 + ch_h > CANVAS_H or cw < new_w or ch_h < new_h)
            canvas[dy0:dy0 + ch_h, dx0:dx0 + cw] = out_crop[sy0:sy0 + ch_h, sx0:sx0 + cw]

            out_name = f"{key}_{idx}.png"
            out_path = os.path.join(OUT_DIR, out_name)
            Image.fromarray(canvas, mode="RGBA").save(out_path, "PNG")

            print(
                f"  {out_name:18s}: src_torso_x={torso_x:5.1f}, src_boot_y={boot_y:5.1f} -> "
                f"placed=({dx0:3d},{dy0:3d}) size={new_w:3d}x{new_h:3d} clipped={clipped}{wm_note}"
            )


if __name__ == "__main__":
    process_all_sheets()
