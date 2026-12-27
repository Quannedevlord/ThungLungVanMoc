"""
Generates smooth Bilinear helper VFX textures for Map 1D Boss v2 under
Assets/Sprites/Boss/Map1D/VFX/ (never touches Docs/boss/ originals or knight armor sprites):
  1. vfx_boss_pulse_ring.png  (256x256, smooth Bilinear double shockwave ring - zero stair-stepping at 6-8u)
  2. vfx_boss_dust_puff.png   (64x64, smooth Bilinear soft stone-dust cloud puff - replaces blocky particle squares)
  3. vfx_boss_soft_shadow.png (128x64, smooth Bilinear elliptical grounding shadow for 1.42x Boss)
Also applies a smooth parabolic bottom-edge feather to Assets/Sprites/Boss/Map1D/VFX/vfx_boss_light_pillar.png
so vertical pillars blend organically into the floor with zero horizontal "+" cross-bar.
"""
import os
import math
import numpy as np
from PIL import Image

VFX_DIR = os.path.join("Assets", "Sprites", "Boss", "Map1D", "VFX")
os.makedirs(VFX_DIR, exist_ok=True)


def make_pulse_ring(size=256):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    half = (size - 1) * 0.5
    nx = (x - half) / half
    ny = (y - half) / half
    r = np.sqrt(nx * nx + ny * ny)

    # Outer crisp luminous ring around r=0.90 + soft trailing halo + subtle inner ring around r=0.72
    outer_core = np.exp(-((r - 0.90) / 0.022) ** 2)
    outer_glow = np.exp(-((r - 0.89) / 0.068) ** 2) * 0.52
    inner_ring = np.exp(-((r - 0.72) / 0.020) ** 2) * 0.48
    inner_wash = np.exp(-((r - 0.76) / 0.14) ** 2) * 0.14

    # Smooth circular clip before texture edge (r >= 0.985 -> exact 0)
    edge_clip = np.clip((0.985 - r) / 0.045, 0.0, 1.0)
    edge_clip = edge_clip * edge_clip * (3.0 - 2.0 * edge_clip)

    alpha = np.clip((outer_core * 0.94 + outer_glow + inner_ring + inner_wash) * edge_clip, 0.0, 1.0)
    # Keep RGB white-tinted so SpriteRenderer.color cleanly tints cyan, magenta, or gold
    whiteness = np.clip(outer_core * 0.85 + inner_ring * 0.35, 0.0, 1.0)
    rgb = 0.86 + 0.14 * whiteness

    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[:, :, 0] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 1] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 2] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)

    out_path = os.path.join(VFX_DIR, "vfx_boss_pulse_ring.png")
    Image.fromarray(rgba, mode="RGBA").save(out_path, "PNG")
    print(f"Saved {out_path} ({size}x{size})")


def make_dust_puff(size=64):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    half = (size - 1) * 0.5
    nx = (x - half) / half
    ny = (y - half) / half

    # Soft multi-lobe organic cloud puff (zero sharp square corners)
    lobes = [
        (0.00, 0.00, 0.44, 0.85),
        (-0.22, 0.08, 0.34, 0.55),
        (0.24, 0.04, 0.33, 0.52),
        (0.04, -0.20, 0.32, 0.48),
        (-0.10, 0.22, 0.30, 0.44),
    ]
    density = np.zeros_like(nx)
    for cx, cy, rad, weight in lobes:
        d2 = ((nx - cx) ** 2 + (ny - cy) ** 2) / (rad * rad)
        density += weight * np.exp(-d2 * 1.45)

    r = np.sqrt(nx * nx + ny * ny)
    edge = np.clip((0.94 - r) / 0.26, 0.0, 1.0)
    edge = edge * edge * (3.0 - 2.0 * edge)
    alpha = np.clip(density * edge * 0.78, 0.0, 1.0)

    # Subtle top-lit shading inside the puff
    shade = np.clip(0.84 + (-ny) * 0.14, 0.72, 1.0)
    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[:, :, 0] = np.clip(shade * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 1] = np.clip(shade * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 2] = np.clip(shade * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)

    out_path = os.path.join(VFX_DIR, "vfx_boss_dust_puff.png")
    Image.fromarray(rgba, mode="RGBA").save(out_path, "PNG")
    print(f"Saved {out_path} ({size}x{size})")


def make_soft_shadow(w=128, h=64):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    cx = (w - 1) * 0.5
    cy = (h - 1) * 0.5
    nx = (x - cx) / (cx - 2.0)
    ny = (y - cy) / (cy - 2.0)
    d2 = nx * nx + ny * ny

    # Smooth Gaussian-like elliptical grounding shadow (darkest at foot core, feathered to exact 0)
    edge = np.clip(1.0 - d2, 0.0, 1.0)
    alpha = (edge ** 1.65) * 0.62

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = 14
    rgba[:, :, 1] = 8
    rgba[:, :, 2] = 24
    rgba[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)

    out_path = os.path.join(VFX_DIR, "vfx_boss_soft_shadow.png")
    Image.fromarray(rgba, mode="RGBA").save(out_path, "PNG")
    print(f"Saved {out_path} ({w}x{h})")


def soften_light_pillar_base():
    """
    Rebuilds Assets/Sprites/Boss/Map1D/VFX/vfx_boss_light_pillar.png (128x384) as a pure smooth
    wide Gaussian bell-curve light pillar reaching exact alpha=0 cleanly before left/right/bottom edges.
    Guarantees zero flat-sided magenta rectangle edges at both Target-Locked Strike & Death scales
    while keeping Docs/boss/ original untouched!
    """
    pillar_path = os.path.join(VFX_DIR, "vfx_boss_light_pillar.png")
    w, h = 128, 384
    y_idx = np.arange(h, dtype=np.float32)[:, None]
    x_idx = np.arange(w, dtype=np.float32)[None, :]
    cx = (w - 1) * 0.5
    nx = np.abs(x_idx - cx) / cx          # 0 at center, 1 at left/right edge
    from_bot = (h - 1) - y_idx            # 0 at bottom, h-1 at top
    ny = from_bot / float(h - 1)          # 0 at bottom -> 1 at top

    # Wide silky horizontal bell-curve spanning full width (smoothly hits 0 by nx=0.94 — zero steep cliff!)
    edge_clip = np.clip((0.94 - nx) / 0.38, 0.0, 1.0)
    edge_clip = edge_clip * edge_clip * (3.0 - 2.0 * edge_clip)
    outer_halo = np.exp(-(nx * nx) * 4.8) * 0.62
    mid_glow = np.exp(-(nx * nx) * 14.0) * 0.42
    inner_core = np.exp(-(nx * nx) * 42.0) * 0.36
    horiz = np.clip((outer_halo + mid_glow + inner_core) * edge_clip, 0.0, 1.0)

    # Smooth rounded parabolic base fade (y=0..44) + top soft fade (top 12%)
    bot_start = 4.0 + (nx * nx) * 32.0
    bot_t = np.clip((from_bot - bot_start) / 36.0, 0.0, 1.0)
    bot_fade = bot_t * bot_t * (3.0 - 2.0 * bot_t)

    top_t = np.clip((1.0 - ny) / 0.14, 0.0, 1.0)
    top_fade = top_t * top_t * (3.0 - 2.0 * top_t)

    alpha = np.clip(horiz * bot_fade * top_fade, 0.0, 1.0)
    # Keep RGB white-tinted & restrained below Bloom 0.96 so SpriteRenderer.color tints cleanly without hard clipping
    whiteness = np.clip(inner_core * 2.2 + mid_glow * 0.5, 0.0, 1.0)
    rgb = 0.80 + 0.14 * whiteness

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, 0] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 1] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 2] = np.clip(rgb * 255.0, 0, 255).astype(np.uint8)
    rgba[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)

    Image.fromarray(rgba, mode="RGBA").save(pillar_path, "PNG")
    mid = rgba[h // 2, :, 3]
    print(f"Rebuilt smooth Gaussian {pillar_path} ({w}x{h}) mid-row alpha every 8px:", [int(mid[x]) for x in range(0, w, 8)])


if __name__ == "__main__":
    make_pulse_ring(512)
    make_dust_puff(64)
    make_soft_shadow(128, 64)
    soften_light_pillar_base()
