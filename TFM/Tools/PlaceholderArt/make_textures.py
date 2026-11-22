"""FX and UI texture generator for Our Liberty.

Usage: python make_textures.py <project_root>

Writes the VFX, HUD, map and prompt textures under Assets/_Project/ and prints
the alpha range of each one.
"""

import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

CREAM = (232, 220, 192)
INK = (59, 42, 30)
BURNT = (112, 78, 46)
STAIN = (150, 112, 70)
MUTED_RED = (142, 59, 50)
GOLD = (201, 164, 92)
WHITE = (255, 255, 255)
SUPERSAMPLE = 4


def pixel_grid(width, height):
    ys, xs = np.mgrid[0:height, 0:width]
    return xs + 0.5, ys + 0.5


def smoothstep(edge0, edge1, value):
    progress = np.clip((value - edge0) / (edge1 - edge0), 0, 1)
    return progress * progress * (3 - 2 * progress)


def blend(base, colour, amount):
    return base * (1 - amount[..., None]) + np.array(colour, float) * amount[..., None]


def compose(rgb, alpha):
    """rgb is one colour or an (h, w, 3) array; a flat colour is kept under transparent
    pixels too, so bilinear filtering never drags in a dark fringe."""
    rgba = np.empty((*alpha.shape, 4), np.uint8)
    rgba[..., :3] = np.clip(np.round(rgb), 0, 255)
    rgba[..., 3] = np.clip(np.round(alpha * 255), 0, 255)
    return rgba


def draw_mask(width, height, paint):
    """Anti-aliased coverage mask: paint(draw, scale) draws at SUPERSAMPLE times the size."""
    big = Image.new("L", (width * SUPERSAMPLE, height * SUPERSAMPLE), 0)
    paint(ImageDraw.Draw(big), SUPERSAMPLE)
    return np.asarray(big.resize((width, height), Image.BOX), float) / 255


def rounded_rect(width, height, inset, radius):
    def paint(draw, scale):
        draw.rounded_rectangle(
            [inset * scale, inset * scale, (width - inset) * scale - 1, (height - inset) * scale - 1],
            radius * scale, fill=255)

    return draw_mask(width, height, paint)


def scan_ring():
    x, y = pixel_grid(256, 256)
    radius = np.hypot(x - 128, y - 128) / 128
    ring = np.exp(-((radius - 0.9) / 0.018) ** 2)
    inner_glow = 0.55 * smoothstep(0.35, 0.9, radius) ** 2
    outer_falloff = 0.55 * (1 - smoothstep(0.9, 0.98, radius))
    return compose(WHITE, np.maximum(ring, np.where(radius <= 0.9, inner_glow, outer_falloff)))


def blob_shadow():
    x, y = pixel_grid(128, 128)
    distance = np.hypot((x - 64) / 60, (y - 64) / 40)
    return compose((0, 0, 0), 0.6 * (1 - smoothstep(0.15, 1.0, distance)))


def slash():
    # Half of a wide ellipse centred near the left edge: tips at the left, bulge to the right.
    x, y = pixel_grid(256, 128)
    u, v = (x - 24) / 216, (y - 64) / 60
    radius = np.hypot(u, v)
    spread = np.clip(u, 0, None) / np.maximum(radius, 1e-6)
    thickness = 0.5 * spread ** 1.4
    band = np.clip((radius - (1 - thickness)) / np.maximum(thickness, 1e-6), 0, 1) ** 1.1
    outer_edge = 1 - smoothstep(0.985, 1.0, radius)
    return compose(WHITE, band * outer_edge * spread ** 0.6)


def hit_spark():
    x, y = pixel_grid(64, 64)
    dx, dy = x - 32, y - 32
    alpha = np.exp(-(np.hypot(dx, dy) / 7) ** 2)
    for point in range(8):
        angle = point * math.pi / 4
        length = 30 if point % 2 == 0 else 19
        along = dx * math.cos(angle) + dy * math.sin(angle)
        across = -dx * math.sin(angle) + dy * math.cos(angle)
        reach = np.clip(1 - along / length, 0, 1)
        ray = np.exp(-(across / (2.2 * reach + 0.4)) ** 2) * reach ** 1.2 * (along > 0)
        alpha = np.maximum(alpha, ray)
    return compose(WHITE, alpha)


def floor_arrow():
    x, y = pixel_grid(128, 128)
    side = np.abs(x - 64)
    slope, half_thickness, half_width = 0.8, 7.0, 46
    alpha = np.zeros_like(x)
    for apex in (22, 60):
        distance = np.abs(y - (apex + side * slope + 9)) / math.hypot(1, slope)
        chevron = np.clip(half_thickness - distance + 0.5, 0, 1) * np.clip(half_width - side + 0.5, 0, 1)
        alpha = np.maximum(alpha, chevron)
    return compose(WHITE, alpha)


def cloud(rng, width, height, cells_x, cells_y=None):
    """Smooth value noise in 0..1: a coarse random grid stretched to the full size."""
    coarse = rng.random((cells_y or cells_x, cells_x)).astype(np.float32)
    return np.asarray(Image.fromarray(coarse).resize((width, height), Image.BICUBIC), float)


def parchment(width, height, seed, stain_count):
    rng = np.random.default_rng(seed)
    x, y = pixel_grid(width, height)
    shortest = min(width, height)
    tone = 0.55 * cloud(rng, width, height, 6) + 0.3 * cloud(rng, width, height, 18) \
        + 0.15 * cloud(rng, width, height, 48)
    fibre = cloud(rng, width, height, width // 10, height)
    grain = rng.normal(0, 1, (height, width))
    brightness = 1 + 0.18 * (tone - 0.5) + 0.07 * (fibre - 0.5) + 0.012 * grain
    paper = np.array(CREAM, float) * brightness[..., None]

    for _ in range(stain_count):
        centre_x, centre_y = rng.uniform(0.15, 0.85) * width, rng.uniform(0.15, 0.85) * height
        size = rng.uniform(0.05, 0.11) * shortest
        wobble = 1 + 0.5 * (cloud(rng, width, height, 12) - 0.5)
        distance = np.hypot(x - centre_x, y - centre_y) / (size * wobble)
        pool = 0.1 * (1 - smoothstep(0.75, 1.0, distance))
        rim = 0.14 * np.exp(-((distance - 0.92) / 0.06) ** 2)
        paper = blend(paper, STAIN, pool + rim)

    edge = np.minimum(np.minimum(x, width - x), np.minimum(y, height - y))
    edge = edge + 0.1 * shortest * (cloud(rng, width, height, 10) - 0.5)
    burn = 0.8 * np.exp(-np.clip(edge, 0, None) / (0.045 * shortest))
    return blend(paper, BURNT, burn)


def hud_parchment():
    return compose(parchment(512, 512, seed=1810, stain_count=5), np.ones((512, 512)))


def frame_lines(width, height, insets_and_widths):
    """Coverage of rectangular ink rules: each (inset, line width) pair draws one rectangle."""
    def paint(draw, scale):
        for inset, line_width in insets_and_widths:
            draw.rectangle(
                [inset * scale, inset * scale, (width - inset) * scale - 1, (height - inset) * scale - 1],
                outline=255, width=line_width * scale)

    return draw_mask(width, height, paint)


def panel_frame():
    size = 128
    paper = rounded_rect(size, size, 0, 5)
    border = rounded_rect(size, size, 6, 3) - rounded_rect(size, size, 8, 2)
    colour = blend(np.full((size, size, 3), CREAM, float), INK, border)
    return compose(colour, paper)


def vignette():
    x, y = pixel_grid(512, 288)
    distance = np.hypot((x - 256) / 256, (y - 144) / 144)
    return compose(WHITE, smoothstep(0.4, 1.0, distance))


def compass_rose(width, height, centre, radius):
    cx, cy = centre

    def ray(angle, length):
        return (cx + math.sin(angle) * length, cy - math.cos(angle) * length)

    def paint(draw, scale):
        def scaled(points):
            return [(px * scale, py * scale) for px, py in points]

        for ring_radius, line_width in ((radius, 2), (radius * 0.55, 1)):
            draw.ellipse(scaled([(cx - ring_radius, cy - ring_radius), (cx + ring_radius, cy + ring_radius)]),
                         outline=255, width=line_width * scale)
        for point in range(8):
            angle = point * math.pi / 4
            is_cardinal = point % 2 == 0
            tip = ray(angle, radius * (1.25 if is_cardinal else 0.78))
            base = radius * (0.17 if is_cardinal else 0.12)
            left, right = ray(angle - math.pi / 2, base), ray(angle + math.pi / 2, base)
            draw.polygon(scaled([tip, left, (cx, cy)]), fill=255 if is_cardinal else None, outline=255)
            draw.polygon(scaled([tip, right, (cx, cy)]), outline=255)
        top = cy - radius * 1.25 - 22
        draw.line(scaled([(cx - 5, top + 14), (cx - 5, top), (cx + 5, top + 14), (cx + 5, top)]),
                  fill=255, width=2 * scale, joint="curve")

    return draw_mask(width, height, paint)


def map_parchment():
    width, height = 1024, 768
    paper = parchment(width, height, seed=1822, stain_count=3)
    paper = blend(paper, INK, 0.7 * frame_lines(width, height, ((18, 2), (24, 1))))
    paper = blend(paper, INK, 0.38 * compass_rose(width, height, (124, height - 124), 68))
    return compose(paper, np.ones((height, width)))


def inked_shape(size, points, fill):
    """Filled polygon with a dark ink outline, anti-aliased by supersampling."""
    scale = SUPERSAMPLE
    big = Image.new("RGBA", (size * scale, size * scale), (*INK, 0))
    scaled = [(px * scale, py * scale) for px, py in points]
    draw = ImageDraw.Draw(big)
    draw.polygon(scaled, fill=(*fill, 255))
    draw.line(scaled + scaled[:2], fill=(*INK, 255), width=3 * scale, joint="curve")
    return np.asarray(big.resize((size, size), Image.BOX))


def marker_player():
    return inked_shape(64, [(32, 6), (54, 56), (32, 45), (10, 56)], MUTED_RED)


def marker_objective():
    points = []
    for corner in range(10):
        angle = corner * math.pi / 5
        radius = 26 if corner % 2 == 0 else 11
        points.append((32 + math.sin(angle) * radius, 33 - math.cos(angle) * radius))
    return inked_shape(64, points, GOLD)


def marker_door():
    return compose(WHITE, rounded_rect(32, 32, 3, 6))


def prompt_dot():
    x, y = pixel_grid(32, 32)
    return compose(WHITE, np.clip(14 - np.hypot(x - 16, y - 16) + 0.5, 0, 1))


def key_cap():
    size = 64
    x, y = pixel_grid(size, size)
    cap = rounded_rect(size, size, 1, 9)
    face = rounded_rect(size, size, 3, 7)
    colour = np.full((size, size, 3), CREAM, float)
    colour = blend(colour, tuple(channel * 0.8 for channel in CREAM), 0.9 * smoothstep(52, 56, y))
    colour = blend(colour, INK, np.clip(cap - face, 0, 1))
    return compose(colour, cap)


TEXTURES = (
    ("VFX/T_ScanRing.png", (256, 256), scan_ring),
    ("VFX/T_BlobShadow.png", (128, 128), blob_shadow),
    ("VFX/T_Slash.png", (256, 128), slash),
    ("VFX/T_HitSpark.png", (64, 64), hit_spark),
    ("VFX/T_FloorArrow.png", (128, 128), floor_arrow),
    ("UI/HUD/T_Parchment.png", (512, 512), hud_parchment),
    ("UI/HUD/T_PanelFrame.png", (128, 128), panel_frame),
    ("UI/HUD/T_Vignette.png", (512, 288), vignette),
    ("UI/Map/T_MapParchment.png", (1024, 768), map_parchment),
    ("UI/Map/T_MarkerPlayer.png", (64, 64), marker_player),
    ("UI/Map/T_MarkerObjective.png", (64, 64), marker_objective),
    ("UI/Map/T_MarkerDoor.png", (32, 32), marker_door),
    ("UI/Prompts/T_PromptDot.png", (32, 32), prompt_dot),
    ("UI/Prompts/T_KeyCap.png", (64, 64), key_cap),
)
OPAQUE = ("T_Parchment.png", "T_MapParchment.png")


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    project_root = Path(sys.argv[1])
    if not (project_root / "Assets").is_dir():
        sys.exit(f"{project_root} is not a Unity project root (no Assets folder)")
    content_root = project_root / "Assets" / "_Project"

    for relative_path, (width, height), build in TEXTURES:
        rgba = build()
        path = content_root / relative_path
        alpha = rgba[..., 3]
        assert rgba.shape == (height, width, 4), f"{path.name}: built {rgba.shape[1]}x{rgba.shape[0]}"
        assert alpha.max() > 0, f"{path.name}: fully transparent"
        assert path.name not in OPAQUE or alpha.min() == 255, f"{path.name}: must be opaque"
        path.parent.mkdir(parents=True, exist_ok=True)
        Image.fromarray(rgba).save(path)
        print(f"{relative_path:30} {width}x{height}  alpha {alpha.min()}..{alpha.max()}")
    print(f"wrote {len(TEXTURES)} textures to {content_root}")


if __name__ == "__main__":
    main()
