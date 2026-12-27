"""
Offline image preprocessing pipeline for Map 1D Boss v2 (ThungLungVanMoc).
Strictly resides outside Assets/ (Docs/boss_tools/).
Leaves Docs/boss/ originals untouched and exports clean RGBA PNGs into Assets/Sprites/Boss/Map1D/.
"""

import os
import shutil
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC_DIR = os.path.join(ROOT, "Docs", "boss")
OUT_CHAR = os.path.join(ROOT, "Assets", "Sprites", "Boss", "Map1D", "Characters")
OUT_PORT = os.path.join(ROOT, "Assets", "Sprites", "Boss", "Map1D", "Portraits")
OUT_VFX = os.path.join(ROOT, "Assets", "Sprites", "Boss", "Map1D", "VFX")
OUT_AUDIO = os.path.join(ROOT, "Assets", "Audio", "Boss", "Map1D")

for d in (OUT_CHAR, OUT_PORT, OUT_VFX, OUT_AUDIO):
    os.makedirs(d, exist_ok=True)


def load_rgb(name: str) -> np.ndarray:
    """Safely open PNG/JPEG/WEBP bytes regardless of .png extension and return uint8 RGB."""
    path = os.path.join(SRC_DIR, name)
    with Image.open(path) as im:
        return np.array(im.convert("RGB"), dtype=np.uint8)


def is_green_bg(rgb: np.ndarray) -> np.ndarray:
    r = rgb[:, :, 0].astype(np.int16)
    g = rgb[:, :, 1].astype(np.int16)
    b = rgb[:, :, 2].astype(np.int16)
    # Bright chroma green (#00FF00 plus compression fringes)
    green_dom = g - np.maximum(r, b)
    return (g > 155) & (green_dom > 68) & (r < 140) & (b < 140)


def flood_fill_bg(mask: np.ndarray) -> np.ndarray:
    """Connected component flood fill from image edges so interior accents aren't cut out."""
    h, w = mask.shape
    visited = np.zeros((h, w), dtype=bool)
    stack = []
    for x in range(w):
        if mask[0, x]:
            visited[0, x] = True
            stack.append((0, x))
        if mask[h - 1, x]:
            visited[h - 1, x] = True
            stack.append((h - 1, x))
    for y in range(h):
        if mask[y, 0] and not visited[y, 0]:
            visited[y, 0] = True
            stack.append((y, 0))
        if mask[y, w - 1] and not visited[y, w - 1]:
            visited[y, w - 1] = True
            stack.append((y, w - 1))

    while stack:
        cy, cx = stack.pop()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and mask[ny, nx]:
                visited[ny, nx] = True
                stack.append((ny, nx))
    return visited


def remove_corner_watermark_green(rgb: np.ndarray, corner_frac: float = 0.16) -> np.ndarray:
    """Erase isolated Gemini 4-point diamond watermark sitting on green background in bottom-right corner."""
    out = rgb.copy()
    h, w, _ = out.shape
    y0 = int(h * (1.0 - corner_frac))
    x0 = int(w * (1.0 - corner_frac))
    roi = out[y0:, x0:]
    # Watermark on bright green is pale greenish-white: G very high (>220), R & B > 60 and close to each other
    r = roi[:, :, 0].astype(np.int16)
    g = roi[:, :, 1].astype(np.int16)
    b = roi[:, :, 2].astype(np.int16)
    wm = (g > 215) & (r > 35) & (b > 35) & (np.abs(r - b) < 40) & (g >= np.maximum(r, b))
    roi[wm] = (0, 255, 0)
    out[y0:, x0:] = roi
    return out


def chroma_key_rgba(rgb: np.ndarray, erase_br_watermark: bool = True, interior_holes: bool = True) -> np.ndarray:
    """Clean green-screen chroma key with boundary despill and zero green fringe."""
    work = remove_corner_watermark_green(rgb) if erase_br_watermark else rgb.copy()
    raw_green = is_green_bg(work)
    bg = raw_green if interior_holes else flood_fill_bg(raw_green)

    # Also catch tight 1-2px green anti-aliased fringe pixels adjacent to bg
    h, w, _ = work.shape
    dilated = bg.copy()
    dilated[1:, :] |= bg[:-1, :]
    dilated[:-1, :] |= bg[1:, :]
    dilated[:, 1:] |= bg[:, :-1]
    dilated[:, :-1] |= bg[:, 1:]

    r = work[:, :, 0].astype(np.int16)
    g = work[:, :, 1].astype(np.int16)
    b = work[:, :, 2].astype(np.int16)
    green_dom = g - np.maximum(r, b)
    fringe_kill = dilated & (~bg) & (g > 115) & (green_dom > 32)
    bg |= fringe_kill

    # Mild despill on 1-2px surviving outline/boundary pixels
    border = np.zeros_like(bg)
    border[1:, :] |= bg[:-1, :]
    border[:-1, :] |= bg[1:, :]
    border[:, 1:] |= bg[:, :-1]
    border[:, :-1] |= bg[:, 1:]
    border &= ~bg

    out_rgb = work.copy()
    br_r = out_rgb[:, :, 0].astype(np.int16)
    br_g = out_rgb[:, :, 1].astype(np.int16)
    br_b = out_rgb[:, :, 2].astype(np.int16)
    max_rb = np.maximum(br_r, br_b)
    spill = border & (br_g > max_rb + 6)
    out_rgb[:, :, 1] = np.where(spill, np.minimum(br_g, max_rb + 4), br_g).astype(np.uint8)

    alpha = np.where(bg, 0, 255).astype(np.uint8)
    rgba = np.dstack([out_rgb, alpha])
    return rgba


def inpaint_cloak_watermark(rgb: np.ndarray) -> np.ndarray:
    """
    Inpaint the faint grey-violet Gemini 4-point diamond watermark resting on the bottom-right
    dark purple hem of boss_cloak.png BEFORE chroma keying, using local plum fabric neighbors.
    """
    out = rgb.copy()
    h, w, _ = out.shape
    # Watermark sits in the lower-right plum cloth fold (~x: 68%..82%, y: 72%..84%)
    y0, y1 = int(h * 0.71), int(h * 0.85)
    x0, x1 = int(w * 0.68), int(w * 0.83)
    roi = out[y0:y1, x0:x1].astype(np.float32)
    r, g, b = roi[:, :, 0], roi[:, :, 1], roi[:, :, 2]

    # The watermark adds pale grey/lavender lift over dark plum cloth (#4D245C / #2E173D),
    # whereas the gold hem trim has R >> B (warm yellow) and green BG has G >> R, B.
    is_bg = (g > 150) & (g - np.maximum(r, b) > 55)
    is_gold = (r - b > 28) & (g > 70)
    # Pale washed-out lavender-grey pixels on the cloth (higher luminance & lower purple saturation than normal plum)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    sat = np.maximum(np.maximum(r, g), b) - np.minimum(np.minimum(r, g), b)
    wm_mask = (~is_bg) & (~is_gold) & (lum > 92) & (sat < 48) & (g > 72)

    # Dilate slightly by 1px to catch watermark feathering
    wm_dil = wm_mask.copy()
    wm_dil[1:, :] |= wm_mask[:-1, :]
    wm_dil[:-1, :] |= wm_mask[1:, :]
    wm_dil[:, 1:] |= wm_mask[:, :-1]
    wm_dil[:, :-1] |= wm_mask[:, 1:]
    wm_dil &= (~is_bg) & (~is_gold)

    # Sample horizontal/vertical clean plum cloth neighbors (fallback #3D1D4C)
    valid_cloth = (~is_bg) & (~is_gold) & (~wm_dil) & (lum > 18) & (lum < 105)
    ys, xs = np.where(wm_dil)
    patched = roi.copy()
    for py, px in zip(ys, xs):
        # Gather clean plum pixels in a ring around (py, px)
        ry0, ry1 = max(0, py - 14), min(roi.shape[0], py + 15)
        rx0, rx1 = max(0, px - 14), min(roi.shape[1], px + 15)
        sub_valid = valid_cloth[ry0:ry1, rx0:rx1]
        if np.any(sub_valid):
            cols = roi[ry0:ry1, rx0:rx1][sub_valid]
            patched[py, px] = np.median(cols, axis=0)
        else:
            patched[py, px] = np.array([62.0, 28.0, 76.0], dtype=np.float32)

    out[y0:y1, x0:x1] = np.clip(patched, 0, 255).astype(np.uint8)
    print(f"  [boss_cloak] Inpainted {len(ys)} watermark pixels on bottom-right plum hem.")
    return out


def bbox_from_alpha(rgba: np.ndarray, thresh: int = 16):
    ys, xs = np.where(rgba[:, :, 3] > thresh)
    if len(xs) == 0:
        return (0, 0, rgba.shape[1], rgba.shape[0])
    return (int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1)


def place_aspect_preserved(
    rgba: np.ndarray,
    canvas_w: int,
    canvas_h: int,
    bbox=None,
    bottom_margin_frac: float = 0.08,
    top_margin_frac: float = 0.04,
    side_margin_frac: float = 0.04,
    center_on_src_x: float = None,
    resample=Image.Resampling.NEAREST,
    flush_bottom: bool = False,
):
    """Crop to bbox, scale uniformly (preserving aspect ratio), and place onto transparent canvas."""
    if bbox is None:
        bbox = bbox_from_alpha(rgba)
    x0, y0, x1, y1 = bbox
    crop = rgba[y0:y1, x0:x1]
    cw, ch = crop.shape[1], crop.shape[0]

    avail_w = canvas_w * (1.0 - 2.0 * side_margin_frac)
    if flush_bottom:
        avail_h = canvas_h * (1.0 - top_margin_frac)
    else:
        avail_h = canvas_h * (1.0 - bottom_margin_frac - top_margin_frac)

    if center_on_src_x is not None:
        # Ensure aligned shaft stays strictly at canvas_w / 2 without clipping either side
        rel_x = center_on_src_x - x0
        max_half_src = max(rel_x, cw - rel_x)
        scale_w = (canvas_w * (0.5 - side_margin_frac)) / max(1.0, max_half_src)
    else:
        scale_w = avail_w / max(1.0, cw)

    scale_h = avail_h / max(1.0, ch)
    scale = min(scale_w, scale_h)

    new_w = max(1, int(round(cw * scale)))
    new_h = max(1, int(round(ch * scale)))

    crop_im = Image.fromarray(crop, mode="RGBA")
    resized = crop_im.resize((new_w, new_h), resample=resample)

    canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
    if center_on_src_x is not None:
        rel_x_scaled = (center_on_src_x - x0) * scale
        paste_x = int(round(canvas_w * 0.5 - rel_x_scaled))
    else:
        paste_x = int(round((canvas_w - new_w) * 0.5))

    if flush_bottom:
        paste_y = canvas_h - new_h
    else:
        bottom_px = int(round(canvas_h * bottom_margin_frac))
        paste_y = canvas_h - bottom_px - new_h
        if paste_y < 0:
            paste_y = 0

    canvas.paste(resized, (paste_x, paste_y), resized)
    return canvas, scale, paste_x, paste_y, new_w, new_h


def process_bodies():
    """Process boss_body_p1 and boss_body_p2 with IDENTICAL union crop/scale/offset."""
    rgba1 = chroma_key_rgba(load_rgb("boss_body_p1.png"), erase_br_watermark=True)
    rgba2 = chroma_key_rgba(load_rgb("boss_body_p2.png"), erase_br_watermark=True)

    b1 = bbox_from_alpha(rgba1)
    b2 = bbox_from_alpha(rgba2)
    union_bbox = (min(b1[0], b2[0]), min(b1[1], b2[1]), max(b1[2], b2[2]), max(b1[3], b2[3]))

    im1, sc, px, py, nw, nh = place_aspect_preserved(
        rgba1, 128, 160, bbox=union_bbox, bottom_margin_frac=0.08, top_margin_frac=0.04, side_margin_frac=0.04
    )
    im2, _, _, _, _, _ = place_aspect_preserved(
        rgba2, 128, 160, bbox=union_bbox, bottom_margin_frac=0.08, top_margin_frac=0.04, side_margin_frac=0.04
    )

    im1.save(os.path.join(OUT_CHAR, "boss_body_p1.png"), "PNG")
    im2.save(os.path.join(OUT_CHAR, "boss_body_p2.png"), "PNG")
    print(f"[boss_body_p1/p2] Locked union bbox={union_bbox} -> 128x160 placed at ({px},{py}) size=({nw}x{nh}) scale={sc:.4f}")

    # Estimate gauntlet/hand pixel coordinates on final 128x160 for WeaponPivot & ShieldPivot sanity check
    arr = np.array(im1)
    # Hands lie around y = 55%..68% from top (i.e. 32%..45% from bottom) at left-most & right-most arm columns
    y_hand_band = slice(int(160 * 0.56), int(160 * 0.66))
    band_alpha = arr[y_hand_band, :, 3] > 128
    xs_left = np.where(band_alpha[:, :45])[1]
    xs_right = np.where(band_alpha[:, 83:])[1] + 83
    if len(xs_left) and len(xs_right):
        left_x = float(np.median(xs_left))
        right_x = float(np.median(xs_right))
        hand_y_from_bottom = 160.0 - (160.0 * 0.61)
        # Body pivot is (0.5, 0.08) -> pivot_x = 64px, pivot_y = 12.8px from bottom; PPU = 64
        shield_dx = (left_x - 64.0) / 64.0
        weapon_dx = (right_x - 64.0) / 64.0
        hand_dy = (hand_y_from_bottom - 12.8) / 64.0
        print(f"  [Hands Estimate @ 64 PPU] Shield hand local=({shield_dx:.2f}, {hand_dy:.2f}), Weapon hand local=({weapon_dx:.2f}, {hand_dy:.2f})")


def measure_vertical_shaft_x(rgba: np.ndarray, y_frac_lo: float = 0.42, y_frac_hi: float = 0.78) -> float:
    """Measure the exact X center of a vertical polearm/scythe shaft in source pixel coordinates."""
    h, w, _ = rgba.shape
    y0, y1 = int(h * y_frac_lo), int(h * y_frac_hi)
    xs_centers = []
    for y in range(y0, y1):
        cols = np.where(rgba[y, :, 3] > 128)[0]
        if 8 <= len(cols) <= int(w * 0.16):
            xs_centers.append(0.5 * (cols[0] + cols[-1]))
    if not xs_centers:
        b = bbox_from_alpha(rgba)
        return 0.5 * (b[0] + b[2])
    return float(np.median(xs_centers))


def process_weapons_and_parts():
    # 1. boss_cloak.png -> 128x152 (inpaint watermark on plum hem BEFORE cutout!)
    cloak_rgb = inpaint_cloak_watermark(load_rgb("boss_cloak.png"))
    cloak_rgba = chroma_key_rgba(cloak_rgb, erase_br_watermark=False)
    cloak_im, _, _, _, _, _ = place_aspect_preserved(
        cloak_rgba, 128, 152, bottom_margin_frac=0.08, top_margin_frac=0.04, side_margin_frac=0.04
    )
    cloak_im.save(os.path.join(OUT_CHAR, "boss_cloak.png"), "PNG")
    print("[boss_cloak] Saved 128x152")

    # 2. boss_tower_shield.png -> 64x96 (centered)
    shield_rgba = chroma_key_rgba(load_rgb("boss_tower_shield.png"), erase_br_watermark=True)
    shield_im, _, _, _, _, _ = place_aspect_preserved(
        shield_rgba, 64, 96, bottom_margin_frac=0.05, top_margin_frac=0.05, side_margin_frac=0.05
    )
    shield_im.save(os.path.join(OUT_CHAR, "boss_tower_shield.png"), "PNG")
    print("[boss_tower_shield] Saved 64x96")

    # 3. boss_halberd_p1.png -> 48x144 (align X=50% dead-center on WOODEN SHAFT!)
    halb_rgba = chroma_key_rgba(load_rgb("boss_halberd_p1.png"), erase_br_watermark=True)
    halb_bbox = bbox_from_alpha(halb_rgba)
    halb_shaft_x = measure_vertical_shaft_x(halb_rgba, 0.40, 0.80)
    halb_im, h_sc, h_px, h_py, h_nw, h_nh = place_aspect_preserved(
        halb_rgba, 48, 144, bbox=halb_bbox, bottom_margin_frac=0.04, top_margin_frac=0.04, side_margin_frac=0.02,
        center_on_src_x=halb_shaft_x
    )
    halb_im.save(os.path.join(OUT_CHAR, "boss_halberd_p1.png"), "PNG")
    # Leather wrap grip sits around ~25% up from the pommel of the halberd
    halb_arr = np.array(halb_im)
    halb_shaft_x_out = measure_vertical_shaft_x(halb_arr, 0.45, 0.82)
    halb_pivot_x = halb_shaft_x_out / 48.0
    # Pommel is near bottom (y ~ 138px from top), leather grip is roughly 22-26% from bottom of 144px canvas
    halb_pivot_y = 0.24
    print(f"[boss_halberd_p1] Saved 48x144 | src_shaft_x={halb_shaft_x:.1f} -> out_shaft_x={halb_shaft_x_out:.2f}/48 (pivotX={halb_pivot_x:.4f}, pivotY={halb_pivot_y:.4f})")

    # 4. boss_scythe_p2.png -> 80x152 (blade curving +X; measure exact normalized shaft X & grip Y)
    scy_rgba = chroma_key_rgba(load_rgb("boss_scythe_p2.png"), erase_br_watermark=True)
    scy_bbox = bbox_from_alpha(scy_rgba)
    scy_shaft_x = measure_vertical_shaft_x(scy_rgba, 0.42, 0.82)
    scy_im, s_sc, s_px, s_py, s_nw, s_nh = place_aspect_preserved(
        scy_rgba, 80, 152, bbox=scy_bbox, bottom_margin_frac=0.04, top_margin_frac=0.04, side_margin_frac=0.03
    )
    scy_im.save(os.path.join(OUT_CHAR, "boss_scythe_p2.png"), "PNG")
    scy_arr = np.array(scy_im)
    scy_shaft_x_out = measure_vertical_shaft_x(scy_arr, 0.45, 0.82)
    scy_pivot_x = scy_shaft_x_out / 80.0
    # Leather grip wrap on scythe sits around y = 66%..80% from top (i.e. ~25% from bottom)
    scy_pivot_y = 0.25
    print(f"[boss_scythe_p2] Saved 80x152 | src_shaft_x={scy_shaft_x:.1f} -> out_shaft_x={scy_shaft_x_out:.2f}/80 (pivotX={scy_pivot_x:.4f}, pivotY={scy_pivot_y:.4f})")

    # 5. boss_back_tendril_p2.png -> 64x128 (base centered X=50%, ~8% above bottom)
    bt_rgba = chroma_key_rgba(load_rgb("boss_back_tendril_p2.png"), erase_br_watermark=True)
    bt_bbox = bbox_from_alpha(bt_rgba)
    # Find base X center in bottom 10% of the tendril bbox
    bt_y_base0 = int(bt_bbox[3] - (bt_bbox[3] - bt_bbox[1]) * 0.10)
    bt_base_cols = np.where(bt_rgba[bt_y_base0:bt_bbox[3], :, 3] > 128)[1]
    bt_base_x = float(np.median(bt_base_cols)) if len(bt_base_cols) else 0.5 * (bt_bbox[0] + bt_bbox[2])
    bt_im, _, _, _, _, _ = place_aspect_preserved(
        bt_rgba, 64, 128, bbox=bt_bbox, bottom_margin_frac=0.08, top_margin_frac=0.04, side_margin_frac=0.04,
        center_on_src_x=bt_base_x
    )
    bt_im.save(os.path.join(OUT_CHAR, "boss_back_tendril_p2.png"), "PNG")
    print(f"[boss_back_tendril_p2] Saved 64x128 (base_x={bt_base_x:.1f})")

    # 6. boss_dormant_statue.png -> 160x160 (kneeling silhouette centered, base ~8% above bottom)
    # Note: watermark is on the gold shield edge if any — do NOT eat shield pixels, only pure green BG!
    dorm_rgba = chroma_key_rgba(load_rgb("boss_dormant_statue.png"), erase_br_watermark=False)
    dorm_im, _, _, _, _, _ = place_aspect_preserved(
        dorm_rgba, 160, 160, bottom_margin_frac=0.08, top_margin_frac=0.04, side_margin_frac=0.04
    )
    dorm_im.save(os.path.join(OUT_CHAR, "boss_dormant_statue.png"), "PNG")
    print("[boss_dormant_statue] Saved 160x160")

    # 7. boss_portrait_card.png -> 512x512 in Portraits/ (waist flush at bottom edge, crisp Nearest Neighbor)
    port_rgba = chroma_key_rgba(load_rgb("boss_portrait_card.png"), erase_br_watermark=True)
    port_im, _, _, _, _, _ = place_aspect_preserved(
        port_rgba, 512, 512, top_margin_frac=0.03, side_margin_frac=0.02, flush_bottom=True,
        resample=Image.Resampling.NEAREST
    )
    port_im.save(os.path.join(OUT_PORT, "boss_portrait_card.png"), "PNG")
    print("[boss_portrait_card] Saved 512x512 (waist flush bottom)")

    # 8. vfx_boss_void_tendril.png -> 96x160 in VFX/ (base ~3% above bottom)
    vt_rgba = chroma_key_rgba(load_rgb("vfx_boss_void_tendril.png"), erase_br_watermark=True)
    vt_im, _, _, _, _, _ = place_aspect_preserved(
        vt_rgba, 96, 160, bottom_margin_frac=0.03, top_margin_frac=0.03, side_margin_frac=0.04
    )
    vt_im.save(os.path.join(OUT_VFX, "vfx_boss_void_tendril.png"), "PNG")
    print("[vfx_boss_void_tendril] Saved 96x160")

    # 9. vfx_boss_corrupted_decal.png -> 128x128 in VFX/ (centered)
    dec_rgba = chroma_key_rgba(load_rgb("vfx_boss_corrupted_decal.png"), erase_br_watermark=True)
    dec_im, _, _, _, _, _ = place_aspect_preserved(
        dec_rgba, 128, 128, bottom_margin_frac=0.04, top_margin_frac=0.04, side_margin_frac=0.04
    )
    dec_im.save(os.path.join(OUT_VFX, "vfx_boss_corrupted_decal.png"), "PNG")
    print("[vfx_boss_corrupted_decal] Saved 128x128")


def black_mask_to_white_alpha(rgb: np.ndarray, noise_floor: int = 10, mask_br_frac: float = 0.17) -> np.ndarray:
    """Convert black-screen grayscale VFX mask to pure white RGB (255,255,255) with luminance alpha."""
    lum = (0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]).astype(np.float32)
    h, w = lum.shape
    # Erase grey Gemini diamond watermark in bottom-right corner
    if mask_br_frac > 0:
        lum[int(h * (1.0 - mask_br_frac)):, int(w * (1.0 - mask_br_frac)):] = 0.0
    # Clamp dim noise floor below ~4% (10/255) to 0 without wiping thin rune lines
    lum = np.where(lum < noise_floor, 0.0, (lum - noise_floor) / (255.0 - noise_floor) * 255.0)
    alpha = np.clip(np.round(lum), 0, 255).astype(np.uint8)
    white = np.full((h, w, 3), 255, dtype=np.uint8)
    return np.dstack([white, alpha])


def process_black_vfx_masks():
    # 1. vfx_boss_rune_ring.png -> 256x256 (crisp centered 1:1 linework, corner watermark masked)
    rr_rgba = black_mask_to_white_alpha(load_rgb("vfx_boss_rune_ring.png"), noise_floor=10, mask_br_frac=0.18)
    rr_im, _, _, _, _, _ = place_aspect_preserved(
        rr_rgba, 256, 256, bottom_margin_frac=0.03, top_margin_frac=0.03, side_margin_frac=0.03,
        resample=Image.Resampling.LANCZOS
    )
    # Re-boost crispness slightly on pure white RGB
    rr_arr = np.array(rr_im)
    rr_arr[:, :, :3] = 255
    rr_arr[:, :, 3] = np.where(rr_arr[:, :, 3] < 8, 0, rr_arr[:, :, 3])
    Image.fromarray(rr_arr, "RGBA").save(os.path.join(OUT_VFX, "vfx_boss_rune_ring.png"), "PNG")
    print("[vfx_boss_rune_ring] Saved 256x256")

    # 2. vfx_boss_crescent_arc.png -> 128x128 (apex pointing +X, centered)
    ca_rgba = black_mask_to_white_alpha(load_rgb("vfx_boss_crescent_arc.png"), noise_floor=10, mask_br_frac=0.18)
    ca_im, _, _, _, _, _ = place_aspect_preserved(
        ca_rgba, 128, 128, bottom_margin_frac=0.04, top_margin_frac=0.04, side_margin_frac=0.04,
        resample=Image.Resampling.LANCZOS
    )
    ca_arr = np.array(ca_im)
    ca_arr[:, :, :3] = 255
    ca_arr[:, :, 3] = np.where(ca_arr[:, :, 3] < 8, 0, ca_arr[:, :, 3])
    Image.fromarray(ca_arr, "RGBA").save(os.path.join(OUT_VFX, "vfx_boss_crescent_arc.png"), "PNG")
    print("[vfx_boss_crescent_arc] Saved 128x128")

    # 3. vfx_boss_light_pillar.png -> 128x384 (smooth Lanczos, horizontal bell-curve clamp to 0 before edges,
    #    curved parabolic bottom fade ~2-5%, gentle top 10% fade)
    lp_rgba = black_mask_to_white_alpha(load_rgb("vfx_boss_light_pillar.png"), noise_floor=10, mask_br_frac=0.20)
    lp_im = Image.fromarray(lp_rgba, "RGBA").resize((128, 384), resample=Image.Resampling.LANCZOS)
    lp_arr = np.array(lp_im, dtype=np.float32)
    h, w, _ = lp_arr.shape
    cx = (w - 1) * 0.5
    xs = np.arange(w, dtype=np.float32)
    nx = np.abs(xs - cx) / cx  # 0 at center -> 1 at left/right edges
    # Horizontal bell-curve clamp reaching exact 0 before nx=0.92
    h_mask = np.where(nx < 0.92, np.power(np.clip(1.0 - nx / 0.92, 0.0, 1.0), 1.8), 0.0)[None, :]
    ys = np.arange(h, dtype=np.float32)
    # ny: 0 at bottom (y=h-1), 1 at top (y=0)
    ny = (h - 1 - ys) / float(h - 1)
    top_fade = np.clip((1.0 - ny) / 0.10, 0.0, 1.0)
    top_fade = top_fade * top_fade * (3.0 - 2.0 * top_fade)
    # Curved parabolic bottom fade (~2-5%)
    bot_start = (nx[None, :] ** 2) * 0.035
    bot_t = np.clip((ny[:, None] - bot_start) / 0.050, 0.0, 1.0)
    bot_fade = bot_t * bot_t * (3.0 - 2.0 * bot_t)

    alpha = lp_arr[:, :, 3] * h_mask * top_fade[:, None] * bot_fade
    alpha = np.where(alpha < 3.0, 0.0, alpha)
    out_lp = np.zeros((h, w, 4), dtype=np.uint8)
    out_lp[:, :, :3] = 255
    out_lp[:, :, 3] = np.clip(np.round(alpha), 0, 255).astype(np.uint8)
    Image.fromarray(out_lp, "RGBA").save(os.path.join(OUT_VFX, "vfx_boss_light_pillar.png"), "PNG")
    print("[vfx_boss_light_pillar] Saved 128x384 (feathered horizontal + curved bottom + gentle top)")

    # 4. vfx_boss_laser_arrow.png -> 256x48 (crop tightly around horizontal arrow band, fade top/bottom margins to 0)
    la_rgba = black_mask_to_white_alpha(load_rgb("vfx_boss_laser_arrow.png"), noise_floor=10, mask_br_frac=0.22)
    # Find vertical center & horizontal extent of the beam
    ys_la, xs_la = np.where(la_rgba[:, :, 3] > 24)
    y_min, y_max = int(ys_la.min()), int(ys_la.max()) + 1
    x_min, x_max = 0, min(la_rgba.shape[1], int(xs_la.max()) + 12)
    # Pad vertically symmetrically around centerline for clean 48px band
    y_mid = 0.5 * (y_min + y_max)
    half_h = max(int((y_max - y_min) * 0.62), 75)
    cy0 = max(0, int(round(y_mid - half_h)))
    cy1 = min(la_rgba.shape[0], int(round(y_mid + half_h)))
    crop_la = la_rgba[cy0:cy1, x_min:x_max]
    la_im = Image.fromarray(crop_la, "RGBA").resize((256, 48), resample=Image.Resampling.LANCZOS)
    la_arr = np.array(la_im, dtype=np.float32)

    # Fade top/bottom margins smoothly to 0 alpha so zero horizontal seam
    y_idx = np.arange(48, dtype=np.float32)
    dy_norm = np.abs(y_idx - 23.5) / 23.5
    v_fade = np.where(dy_norm < 0.94, np.power(np.clip(1.0 - np.maximum(0.0, dy_norm - 0.55) / 0.39, 0.0, 1.0), 1.6), 0.0)
    # Gentle origin fade on leftmost 6px
    x_idx = np.arange(256, dtype=np.float32)
    left_fade = np.clip(x_idx / 6.0, 0.0, 1.0)
    a_la = la_arr[:, :, 3] * v_fade[:, None] * left_fade[None, :]
    a_la = np.where(a_la < 4.0, 0.0, a_la)
    out_la = np.zeros((48, 256, 4), dtype=np.uint8)
    out_la[:, :, :3] = 255
    out_la[:, :, 3] = np.clip(np.round(a_la), 0, 255).astype(np.uint8)
    Image.fromarray(out_la, "RGBA").save(os.path.join(OUT_VFX, "vfx_boss_laser_arrow.png"), "PNG")

    # Measure where arrowhead starts widening (for 9-slice right border!)
    col_heights = np.sum(out_la[:, :, 3] > 32, axis=0)
    shaft_h = np.median(col_heights[40:160])
    tip_start_cols = np.where(col_heights[160:] > shaft_h + 4)[0]
    right_border = (256 - (160 + int(tip_start_cols[0])) + 4) if len(tip_start_cols) else 44
    print(f"[vfx_boss_laser_arrow] Saved 256x48 | shaft_h={shaft_h:.0f}px, suggested 9-slice rightBorder={right_border}px")


def copy_boss_audio():
    sfx_names = [
        "sfx_boss_step.wav",
        "sfx_boss_heavy_slash.wav",
        "sfx_boss_shield_block.wav",
        "sfx_boss_phase_transform.wav",
        "sfx_boss_rune_slam.wav",
        "sfx_boss_death.wav",
    ]
    copied = []
    for name in sfx_names:
        src = os.path.join(SRC_DIR, name)
        if not os.path.isfile(src):
            src = os.path.join(SRC_DIR, "output_boss_sfx", name)
        if os.path.isfile(src):
            shutil.copy2(src, os.path.join(OUT_AUDIO, name))
            copied.append(src)
        else:
            print(f"  [WARN] Missing SFX: {name}")
    bgm_src = os.path.join(SRC_DIR, "bgm_boss_phase2.ogg")
    if os.path.isfile(bgm_src):
        shutil.copy2(bgm_src, os.path.join(OUT_AUDIO, "bgm_boss_phase2.ogg"))
        print("[Audio] Copied optional bgm_boss_phase2.ogg")
    else:
        print("[Audio] Optional bgm_boss_phase2.ogg not present (left null cleanly).")
    print(f"[Audio] Copied {len(copied)}/6 SFX WAVs into Assets/Audio/Boss/Map1D/ from Docs/boss/")


if __name__ == "__main__":
    process_bodies()
    process_weapons_and_parts()
    process_black_vfx_masks()
    copy_boss_audio()
    print("DONE: All 15 sprites and 6 SFX clips exported cleanly.")
