"""Character sprite generator for Our Liberty.

Usage: python make_sprites.py <project_root> [contact_sheet_path]

Every character is assembled from the same layered parts (legs, torso, arms,
head, hat, weapon). A Look supplies palette and garments, a Pose supplies a
handful of offsets. Frames are written to
Assets/_Project/2D/Characters/<Folder>/<Name>_<dir>_<anim>_<index>.png.
"""

import math
import sys
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

OUTLINE = (22, 17, 24)
EYE = (30, 24, 30)
STEEL = (206, 212, 220)
GUNMETAL = (112, 116, 128)
WOOD = (124, 80, 46)
GOLD = (201, 164, 92)
RIM_SHADE = 0.68
FAR_SHADE = 0.74
DIRECTIONS = ("side", "back", "front")
COVERED_ARMS = ("poncho", "shawl")
MIN_OPAQUE_PIXELS = 60
FOOT_CENTRE_TOLERANCE = 6


def shade(colour, factor):
    return tuple(min(255, int(channel * factor)) for channel in colour)


def nearest(value):
    return math.floor(value + 0.5)


def grow(mask):
    grown = mask.copy()
    grown[1:, :] |= mask[:-1, :]
    grown[:-1, :] |= mask[1:, :]
    grown[:, 1:] |= mask[:, :-1]
    grown[:, :-1] |= mask[:, 1:]
    return grown


class Layer:
    def __init__(self, width, height):
        self.width = width
        self.height = height
        self.rgb = np.zeros((height, width, 3), np.uint8)
        self.mask = np.zeros((height, width), bool)
        self.glow = None

    def blank(self):
        return Layer(self.width, self.height)

    def rect(self, x0, y0, x1, y1, colour):
        x0, y0 = max(x0, 0), max(y0, 0)
        x1, y1 = min(x1, self.width - 1), min(y1, self.height - 1)
        if x0 > x1 or y0 > y1:
            return
        self.rgb[y0:y1 + 1, x0:x1 + 1] = colour
        self.mask[y0:y1 + 1, x0:x1 + 1] = True

    def put(self, x, y, colour):
        self.rect(x, y, x, y, colour)

    def erase(self, x, y):
        if 0 <= x < self.width and 0 <= y < self.height:
            self.mask[y, x] = False

    def recolour(self, x0, y0, x1, y1, colour):
        x0, y0 = max(x0, 0), max(y0, 0)
        window = self.mask[y0:y1 + 1, x0:x1 + 1]
        self.rgb[y0:y1 + 1, x0:x1 + 1][window] = colour

    def segment(self, start, end, thickness, colour):
        """Thick line stepped along its major axis so limbs stay crisp at any angle.

        colour is a tuple or a callable(step, steps) for cuffs, hands and shoes.
        """
        (x0, y0), (x1, y1) = start, end
        steps = max(abs(x1 - x0), abs(y1 - y0)) + 1
        is_upright = abs(y1 - y0) >= abs(x1 - x0)
        offset = thickness // 2
        for step in range(steps):
            progress = step / max(steps - 1, 1)
            x = nearest(x0 + (x1 - x0) * progress)
            y = nearest(y0 + (y1 - y0) * progress)
            pixel = colour(step, steps) if callable(colour) else colour
            if is_upright:
                self.rect(x - offset, y, x - offset + thickness - 1, y, pixel)
            else:
                self.rect(x, y - offset, x, y - offset + thickness - 1, pixel)

    def trapezoid(self, y0, y1, top, bottom, colour):
        rows = max(y1 - y0, 1)
        for y in range(y0, y1 + 1):
            progress = (y - y0) / rows
            left = nearest(top[0] + (bottom[0] - top[0]) * progress)
            right = nearest(top[1] + (bottom[1] - top[1]) * progress)
            self.rect(left, y, right, y, colour)

    def stamp(self, part):
        """Composites part on top and darkens what it touches, which separates overlapping parts."""
        rim = grow(part.mask) & self.mask & ~part.mask
        self.rgb[rim] = (self.rgb[rim] * RIM_SHADE).astype(np.uint8)
        self.rgb[part.mask] = part.rgb[part.mask]
        self.mask |= part.mask
        if part.glow:
            self.glow = part.glow

    def flipped(self):
        mirror = self.blank()
        mirror.rgb = self.rgb[:, ::-1].copy()
        mirror.mask = self.mask[:, ::-1].copy()
        if self.glow:
            (x, y), colour = self.glow
            mirror.glow = ((self.width - 1 - x, y), colour)
        return mirror

    def to_image(self):
        rgba = np.zeros((self.height, self.width, 4), np.uint8)
        rgba[self.mask, :3] = self.rgb[self.mask]
        rgba[self.mask, 3] = 255
        rgba[grow(self.mask) & ~self.mask] = (*OUTLINE, 255)
        if self.glow:
            add_glow(rgba, *self.glow)
        return Image.fromarray(rgba)


def add_glow(rgba, centre, colour, radius=4.6):
    height, width = rgba.shape[:2]
    ys, xs = np.mgrid[0:height, 0:width]
    strength = np.clip(1 - np.hypot(xs - centre[0], ys - centre[1]) / radius, 0, 1)
    is_empty = rgba[..., 3] == 0
    lit = (~is_empty) & (strength > 0)
    warmth = (0.5 * strength)[..., None]
    blended = rgba[..., :3] * (1 - warmth) + np.array(colour) * warmth
    rgba[..., :3][lit] = blended[lit].astype(np.uint8)
    halo = is_empty & (strength > 0.12)
    rgba[..., :3][halo] = colour
    rgba[..., 3][halo] = (170 * strength[halo]).astype(np.uint8)


@dataclass(frozen=True)
class Rig:
    width: int
    height: int
    head_w: int
    head_h: int
    torso_w: int
    torso_side_w: int
    torso_h: int
    leg_w: int
    leg_h: int
    arm_w: int
    arm_len: int

    @property
    def centre(self):
        return self.width // 2

    @property
    def ground(self):
        return self.height - 1

    @property
    def hip_y(self):
        return self.height - self.leg_h

    @property
    def torso_top(self):
        return self.hip_y - self.torso_h

    @property
    def head_top(self):
        return self.torso_top - self.head_h


STANDARD = Rig(32, 48, head_w=10, head_h=10, torso_w=12, torso_side_w=8, torso_h=14,
               leg_w=5, leg_h=15, arm_w=3, arm_len=12)
HEAVY = Rig(40, 56, head_w=12, head_h=11, torso_w=18, torso_side_w=13, torso_h=17,
            leg_w=7, leg_h=19, arm_w=4, arm_len=15)


@dataclass(frozen=True)
class Weapon:
    length: int
    sections: tuple  # (end fraction, colour, thickness), ordered from grip end to tip


BLADE = Weapon(9, ((0.2, (84, 56, 38), 1), (1.0, STEEL, 2)))
MUSKET = Weapon(26, ((0.5, WOOD, 2), (0.8, GUNMETAL, 1), (1.0, STEEL, 1)))
SABER = Weapon(16, ((0.15, GOLD, 2), (1.0, STEEL, 1)))

REST = (0.0, 1.0)


def swing(degrees):
    radians = math.radians(degrees)
    return (math.sin(radians), math.cos(radians))


@dataclass(frozen=True)
class Pose:
    """Offsets for one frame.

    "near" is the character's right side: the camera side when facing right,
    the image-left limb in the front view. Hands are offsets from the shoulder
    in arm lengths. Legs are (ground reach from the hip, foot lift) in pixels.
    Angles: 0 points down, 90 forward, 180 up. loose_weapon_angle makes a
    carried weapon follow the flung hand instead of staying in its carry position.
    """
    bob: int = 0
    lean: int = 0
    head_shift: int = 0
    near_leg: tuple = (1, 0)
    far_leg: tuple = (-1, 0)
    near_hand: tuple = REST
    far_hand: tuple = REST
    weapon_angle: float | None = None
    weapon_grip: float = 0.0
    weapon_to_edge: bool = False
    loose_weapon_angle: float | None = None


POSES = {
    "idle_0": Pose(),
    "idle_1": Pose(bob=1),
    "walk_0": Pose(bob=1, near_leg=(4, 0), far_leg=(-4, 0), near_hand=swing(-28), far_hand=swing(28)),
    "walk_1": Pose(near_leg=(0, 0), far_leg=(-1, 3)),
    "walk_2": Pose(bob=1, near_leg=(-4, 0), far_leg=(4, 0), near_hand=swing(28), far_hand=swing(-28)),
    "walk_3": Pose(near_leg=(-1, 3), far_leg=(0, 0)),
}

BLADE_POSES = {
    "attack_0": Pose(lean=-1, near_leg=(-2, 0), far_leg=(3, 0), near_hand=(-0.5, -0.55),
                     far_hand=swing(55), weapon_angle=215),
    "attack_1": Pose(bob=1, lean=1, near_leg=(5, 0), far_leg=(-4, 0), near_hand=(0.5, 0.3),
                     far_hand=swing(-50), weapon_angle=90, weapon_to_edge=True),
    "attack_2": Pose(bob=1, near_leg=(3, 0), far_leg=(-3, 0), near_hand=(0.55, 0.7),
                     far_hand=swing(-20), weapon_angle=35),
    "block_0": Pose(bob=1, lean=-1, near_leg=(3, 0), far_leg=(-3, 0), near_hand=(0.8, 0.45),
                    far_hand=(0.45, 0.35), weapon_angle=188),
    "hurt_0": Pose(bob=-1, lean=-3, head_shift=-1, near_leg=(3, 0), far_leg=(-3, 0), near_hand=(0.75, 0.55),
                   far_hand=(-0.7, 0.45), loose_weapon_angle=0),
}

MUSKET_POSES = {
    "attack_0": Pose(lean=-1, near_leg=(-2, 0), far_leg=(3, 0), near_hand=(-0.25, 0.6),
                     far_hand=(0.45, 0.45), weapon_angle=97, weapon_grip=0.25),
    "attack_1": Pose(bob=1, lean=2, near_leg=(5, 0), far_leg=(-4, 0), near_hand=(0.0, 0.5),
                     far_hand=(0.5, 0.5), weapon_angle=90, weapon_grip=0.4, weapon_to_edge=True),
    "attack_2": Pose(lean=1, near_leg=(3, 0), far_leg=(-3, 0), near_hand=(-0.1, 0.55),
                     far_hand=(0.55, 0.3), weapon_angle=105, weapon_grip=0.3),
    "block_0": Pose(bob=1, lean=-1, near_leg=(3, 0), far_leg=(-3, 0), near_hand=(0.2, 0.8),
                    far_hand=(0.6, 0.1), weapon_angle=155, weapon_grip=0.3),
    "hurt_0": Pose(bob=-1, lean=-3, head_shift=-1, near_leg=(3, 0), far_leg=(-3, 0), near_hand=(0.75, 0.6),
                   far_hand=(-0.7, 0.45), loose_weapon_angle=150),
}


@dataclass(frozen=True)
class Look:
    name: str
    folder: str
    palette: dict
    rig: Rig = STANDARD
    hair: str = "short"
    hat: str = ""
    top: str = "coat"
    drape: str = ""
    foot_rows: int = 3
    sleeve_length: float = 1.0
    features: frozenset = frozenset()
    weapon: Weapon | None = None
    carry_hand: tuple | None = None
    carry_angles: tuple = (180.0, 180.0)  # (side view, facing views)
    fight_poses: dict = field(default_factory=dict)


SKIN = (200, 150, 110)
BLACK_LEATHER = (30, 27, 32)
UNIFORM_PALETTE = {
    "skin": SKIN, "hair": (66, 44, 30), "top": (38, 52, 112), "facing": (184, 48, 48),
    "belt": (238, 234, 222), "trousers": (228, 226, 214), "shoes": BLACK_LEATHER,
    "hat": (34, 32, 40), "brass": GOLD,
}

LOOKS = (
    Look("Sombra", "Sombra",
         {"skin": (196, 146, 108), "hair": (40, 34, 42), "top": (64, 64, 76), "trousers": (78, 56, 42),
          "shoes": BLACK_LEATHER, "accent": (142, 59, 50)},
         hair="tied", foot_rows=5, features=frozenset({"open_collar"}),
         weapon=BLADE, fight_poses=BLADE_POSES),
    Look("Guard", "Guards", UNIFORM_PALETTE,
         hat="shako", top="uniform", features=frozenset({"cuffs"}),
         weapon=MUSKET, carry_hand=(0.7, 0.72), fight_poses=MUSKET_POSES),
    Look("Warden", "Guards",
         {"skin": (206, 150, 112), "hair": (58, 40, 30), "top": (124, 30, 36), "drape": (124, 30, 36),
          "facing": GOLD, "trousers": (230, 224, 208), "shoes": BLACK_LEATHER, "hat": (30, 28, 36),
          "belt": BLACK_LEATHER},
         rig=HEAVY, hat="bicorne", top="long_coat", drape="tails", foot_rows=8,
         features=frozenset({"cuffs", "epaulettes", "moustache"}),
         weapon=SABER, carry_hand=(0.2, 0.97), carry_angles=(28.0, -8.0), fight_poses=BLADE_POSES),
    Look("Soldier", "Guards",
         UNIFORM_PALETTE | {"top": (104, 124, 150), "facing": (224, 186, 66)},
         hat="shako", top="uniform", features=frozenset({"cuffs"}),
         weapon=MUSKET, carry_hand=(0.7, 0.72)),
    Look("Prisoner", "NPCs",
         {"skin": (190, 144, 108), "hair": (56, 40, 32), "top": (214, 206, 186), "trousers": (112, 80, 54),
          "shoes": (190, 144, 108), "bandage": (248, 246, 238)},
         hair="ragged", top="shirt", foot_rows=2, sleeve_length=0.4,
         features=frozenset({"open_collar", "bandage"})),
    Look("Tomas", "NPCs",
         {"skin": (184, 140, 108), "hair": (182, 182, 178), "top": (66, 54, 52), "sleeve": (178, 168, 148),
          "trousers": (96, 88, 82), "shoes": (184, 140, 108), "hand": (36, 40, 70)},
         hair="balding", top="waistcoat", foot_rows=2,
         features=frozenset({"beard", "stooped"})),
    Look("CitizenA", "NPCs",
         {"skin": (204, 156, 116), "hair": (40, 30, 30), "top": (236, 230, 214), "shawl": (58, 92, 154),
          "drape": (198, 150, 62), "trousers": (150, 110, 50), "shoes": (66, 44, 32)},
         hair="braid", top="shawl", drape="skirt", foot_rows=2,
         features=frozenset({"open_collar"})),
    Look("CitizenB", "NPCs",
         {"skin": (190, 140, 100), "hair": (40, 30, 28), "top": (232, 226, 210), "poncho": (152, 72, 48),
          "stripe": (226, 206, 160), "hat": (222, 192, 112), "band": (110, 74, 44),
          "trousers": (232, 226, 210), "shoes": (126, 94, 62)},
         hat="straw", top="poncho", foot_rows=2),
    Look("Ines", "NPCs",
         {"skin": (206, 158, 120), "hair": (44, 32, 30), "top": (36, 82, 60), "drape": (36, 82, 60),
          "trousers": (40, 34, 36), "shoes": (40, 30, 28), "lantern": (44, 36, 32),
          "glow": (255, 214, 96), "glow_core": (255, 246, 204)},
         hair="hooded", hat="hood", top="cloak", drape="cloak", foot_rows=3,
         features=frozenset({"lantern"}), carry_hand=(0.5, 0.72)),
)


def hand_from(shoulder, offset, arm_len):
    return (shoulder[0] + nearest(offset[0] * arm_len), shoulder[1] + nearest(offset[1] * arm_len))


def arm_colours(look, tint=1.0, is_bandaged=False):
    palette = look.palette
    sleeve = palette.get("sleeve", palette["top"])

    def colour_at(step, steps):
        from_hand = steps - 1 - step
        if from_hand < 2:
            colour = palette.get("hand", palette["skin"])
        elif "cuffs" in look.features and from_hand < 4:
            colour = palette["facing"]
        elif step < steps * look.sleeve_length:
            colour = sleeve
        elif is_bandaged and from_hand < 7:
            colour = shade(palette["bandage"], 1.0 if from_hand % 2 else 0.82)
        else:
            colour = palette["skin"]
        return shade(colour, tint)

    return colour_at


def leg_colours(look, tint=1.0):
    def colour_at(step, steps):
        key = "shoes" if steps - 1 - step < look.foot_rows else "trousers"
        return shade(look.palette[key], tint)

    return colour_at


def draw_arm(body, look, shoulder, hand, tint=1.0, is_bandaged=False):
    part = body.blank()
    part.segment(shoulder, hand, look.rig.arm_w, arm_colours(look, tint, is_bandaged))
    body.stamp(part)


def draw_weapon(body, weapon, grip_point, angle, grip=0.0):
    direction = swing(angle)
    start = [grip_point[axis] - direction[axis] * grip * weapon.length for axis in (0, 1)]
    part = body.blank()
    section_start = 0.0
    for section_end, colour, thickness in weapon.sections:
        ends = [
            tuple(nearest(start[axis] + direction[axis] * fraction * weapon.length) for axis in (0, 1))
            for fraction in (section_start, section_end)
        ]
        part.segment(ends[0], ends[1], thickness, colour)
        section_start = section_end
    body.stamp(part)


def draw_lantern(body, look, hand):
    palette = look.palette
    x, y = hand
    part = body.blank()
    part.put(x, y + 1, palette["lantern"])
    part.rect(x - 1, y + 2, x + 1, y + 2, palette["lantern"])
    part.rect(x - 1, y + 3, x + 1, y + 5, palette["glow"])
    part.put(x, y + 4, palette["glow_core"])
    part.rect(x - 1, y + 6, x + 1, y + 6, palette["lantern"])
    part.glow = ((x, y + 4), palette["glow"])
    body.stamp(part)


def drape_rows(look):
    rig = look.rig
    return {
        "skirt": (rig.hip_y - 3, rig.ground - 2),
        "cloak": (rig.torso_top + 1, rig.ground - 3),
        "tails": (rig.hip_y, rig.hip_y + rig.leg_h // 2),
    }[look.drape]


def draw_head(body, look, view, x0, y0):
    rig, palette = look.rig, look.palette
    x1, y1 = x0 + rig.head_w - 1, y0 + rig.head_h - 1
    box = (x0, y0, x1, y1)
    part = body.blank()
    part.rect(x0, y0, x1, y1, palette["skin"])
    {"front": paint_front_face, "back": paint_back_head, "side": paint_side_face}[view](part, look, box)
    for x, y in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
        part.erase(x, y)
    body.stamp(part)
    if look.hat:
        hat = body.blank()
        {"shako": paint_shako, "bicorne": paint_bicorne, "straw": paint_straw_hat, "hood": paint_hood}[look.hat](
            hat, look, view, box)
        body.stamp(hat)


def paint_plait(part, look, x, y, rows):
    hair = look.palette["hair"]
    for row in range(rows):
        part.rect(x, y + row, x + 1, y + row, hair if row % 2 else shade(hair, 1.9))


def paint_front_face(part, look, box):
    x0, y0, x1, y1 = box
    palette, style = look.palette, look.hair
    hair = palette["hair"]
    mid = (x0 + x1 + 1) // 2
    crown = {"balding": 0, "short": 2, "hooded": 4}.get(style, 3)
    if crown:
        part.rect(x0, y0, x1, y0 + crown - 1, hair)
    sides_end = {"ragged": 7, "braid": 8, "balding": 6}.get(style, 5)
    if style != "hooded":
        for x in (x0, x1):
            part.rect(x, y0 + 1, x, y0 + sides_end, hair)
    if style == "balding":
        for x in (x0 + 1, x1 - 1):
            part.rect(x, y0 + 2, x, y0 + 5, hair)
    if style == "ragged":
        for x in range(x0 + 1, x1, 2):
            part.put(x, y0 + 3, hair)
    for x in (mid - 2, mid + 1):
        part.rect(x, y0 + 4, x, y0 + 5, EYE)
    if "beard" in look.features:
        part.rect(x0 + 1, y1 - 3, x1 - 1, y1, hair)
        part.rect(mid - 1, y1 - 2, mid, y1 - 2, shade(hair, 0.55))
        part.rect(x0 + 2, y1 + 1, x1 - 2, y1 + 2, hair)
        part.rect(mid - 2, y1 + 3, mid + 1, y1 + 3, hair)
    if "moustache" in look.features:
        part.rect(mid - 3, y1 - 3, mid + 2, y1 - 3, hair)
        part.rect(mid - 1, y1 - 1, mid, y1 - 1, shade(palette["skin"], 0.7))
    if style == "braid":
        paint_plait(part, look, x1, y1 + 1, 9)


def paint_back_head(part, look, box):
    x0, y0, x1, y1 = box
    palette, style = look.palette, look.hair
    hair = palette["hair"]
    mid = (x0 + x1 + 1) // 2
    part.rect(x0, y0, x1, y1 - 2, hair)
    for x in (x0, x0 + 1, x1 - 1, x1):
        part.erase(x, y1 - 1)
        part.erase(x, y1)
    if style == "balding":
        part.rect(x0 + 2, y0, x1 - 2, y0 + 3, palette["skin"])
    if style == "ragged":
        for x in range(x0, x1 + 1, 2):
            part.put(x, y1 - 1, hair)
    if style == "tied":
        part.rect(mid - 1, y1 - 3, mid, y1 + 5, hair)
        part.rect(mid - 1, y1 - 3, mid, y1 - 3, palette["accent"])
    if style == "braid":
        paint_plait(part, look, mid - 1, y1 - 2, 12)


def paint_side_face(part, look, box):
    x0, y0, x1, y1 = box
    palette, style = look.palette, look.hair
    hair, skin = palette["hair"], palette["skin"]
    crown = {"balding": 0, "short": 2}.get(style, 3)
    if crown:
        part.rect(x0, y0, x1 - 1, y0 + crown - 1, hair)
    part.rect(x0, y0 + (2 if style == "balding" else 0), x0 + (2 if style == "short" else 3), y1 - 2, hair)
    part.rect(x1 - 2, y0 + 4, x1 - 2, y0 + 5, EYE)
    part.put(x1 + 1, y0 + 6, skin)
    part.put(x0 + 4, y0 + 5, shade(skin, 0.78))
    if style == "ragged":
        part.rect(x0, y1 - 1, x0 + 2, y1 - 1, hair)
        part.put(x1 - 1, y0 + 3, hair)
    if style == "tied":
        part.rect(x0 - 2, y0 + 3, x0 - 1, y0 + 4, hair)
        part.rect(x0 - 3, y0 + 4, x0 - 2, y0 + 9, hair)
        part.rect(x0 - 1, y0 + 3, x0 - 1, y0 + 4, palette["accent"])
    if style == "braid":
        paint_plait(part, look, x0 - 1, y1 - 4, 13)
    if "beard" in look.features:
        part.rect(x1 - 4, y1 - 3, x1, y1, hair)
        part.rect(x1 - 3, y1 + 1, x1 + 1, y1 + 2, hair)
        part.put(x1 - 1, y1 - 2, shade(hair, 0.55))
    if "moustache" in look.features:
        part.rect(x1 - 2, y1 - 3, x1 + 1, y1 - 3, hair)


def paint_shako(part, look, view, box):
    x0, y0, x1, _ = box
    palette = look.palette
    mid = (x0 + x1 + 1) // 2
    if view == "side":
        part.rect(x0 + 1, y0 - 6, x1, y0 + 1, palette["hat"])
        part.rect(x1 + 1, y0 + 1, x1 + 2, y0 + 1, palette["hat"])
        part.rect(x1, y0 - 3, x1, y0 - 1, palette["brass"])
        part.rect(x1 - 2, y0 - 8, x1 - 1, y0 - 7, palette["facing"])
    else:
        part.rect(x0, y0 - 6, x1, y0 + 1, palette["hat"])
        part.rect(mid - 1, y0 - 8, mid, y0 - 7, palette["facing"])
        if view == "front":
            part.rect(x0 - 1, y0 + 2, x1 + 1, y0 + 2, palette["hat"])
            part.rect(mid - 1, y0 - 3, mid, y0 - 1, palette["brass"])
    part.recolour(x0, y0 - 6, x1, y0 - 6, shade(palette["hat"], 1.8))


def paint_bicorne(part, look, view, box):
    x0, y0, x1, _ = box
    palette = look.palette
    mid = (x0 + x1 + 1) // 2
    half_widths = (2, 3, 4, 5, 6, 6, 7, 7) if view == "side" else (3, 5, 7, 9, 10, 11, 11, 11)
    for row, half in enumerate(half_widths):
        part.rect(mid - half, y0 - 6 + row, mid - 1 + half, y0 - 6 + row, palette["hat"])
    for x in range(part.width):
        column = np.flatnonzero(part.mask[:, x])
        if column.size:
            part.put(x, int(column[0]), palette["facing"])
    if view == "front":
        part.rect(mid - 1, y0 - 3, mid, y0 - 2, palette["facing"])


def paint_straw_hat(part, look, view, box):
    x0, y0, x1, _ = box
    palette = look.palette
    part.rect(x0 + 1, y0 - 3, x1 - 1, y0, palette["hat"])
    part.erase(x0 + 1, y0 - 3)
    part.erase(x1 - 1, y0 - 3)
    part.rect(x0 + 1, y0, x1 - 1, y0, palette["band"])
    part.rect(x0 - 4, y0 + 1, x1 + 4, y0 + 1, palette["hat"])
    part.rect(x0 - 3, y0 + 2, x1 + 3, y0 + 2, shade(palette["hat"], 0.8))


def paint_hood(part, look, view, box):
    x0, y0, x1, y1 = box
    cloth = look.palette["drape"]
    mid = (x0 + x1 + 1) // 2
    if view == "front":
        part.rect(x0 - 1, y0 - 1, x1 + 1, y0 + 2, cloth)
        part.rect(x0 - 1, y0 + 3, x0 + 1, y1 + 1, cloth)
        part.rect(x1 - 1, y0 + 3, x1 + 1, y1 + 1, cloth)
        part.rect(mid - 1, y0 - 2, mid, y0 - 2, cloth)
    elif view == "back":
        part.rect(x0 - 1, y0 - 1, x1 + 1, y1 + 1, cloth)
        part.rect(mid - 1, y0 - 2, mid, y0 - 2, cloth)
        part.rect(mid - 1, y0 + 2, mid - 1, y1 + 1, shade(cloth, 0.75))
    else:
        part.rect(x0 - 1, y0 - 1, x1 - 1, y0 + 2, cloth)
        part.rect(x0 - 1, y0 + 3, x1 - 4, y1 + 1, cloth)
        part.rect(x0 - 2, y0 + 2, x0 - 2, y0 + 7, cloth)
        part.erase(x1 - 1, y0 - 1)
    part.erase(x0 - 1, y0 - 1)
    if view != "side":
        part.erase(x1 + 1, y0 - 1)


def paint_ragged_hem(part, look, x0, x1, bottom):
    for x in range(x0, x1 + 1):
        if (x - x0) % 3 == 0:
            part.erase(x, bottom)
        elif (x - x0) % 3 == 1:
            part.put(x, bottom + 1, look.palette["top"])


def draw_facing_torso(body, look, top, is_back):
    rig, palette = look.rig, look.palette
    x0 = rig.centre - rig.torso_w // 2
    x1 = x0 + rig.torso_w - 1
    mid = rig.centre
    bottom = top + rig.torso_h + 1
    waist = bottom - 5
    part = body.blank()
    part.rect(x0, top, x1, bottom, palette["top"])
    part.erase(x0, top)
    part.erase(x1, top)
    if "open_collar" in look.features and not is_back:
        part.rect(mid - 2, top, mid + 1, top, palette["skin"])
        part.rect(mid - 1, top + 1, mid, top + 1, palette["skin"])
    if look.top == "coat":
        part.rect(x0, waist, x1, waist + 1, palette["accent"])
        part.rect(x1 - 2, waist + 2, x1 - 1, waist + 6, palette["accent"])
    elif look.top == "uniform":
        part.rect(mid - 2, top, mid + 1, top, palette["facing"])
        part.segment((x0 + 2, top + 1), (x1 - 1, bottom - 3), 2, palette["belt"])
        part.segment((x1 - 1, top + 1), (x0 + 2, bottom - 3), 2, palette["belt"])
        if is_back:
            part.rect(x1 - 4, bottom - 5, x1 - 1, bottom - 3, palette["hat"])
            part.rect(x0 + 1, bottom + 1, x1 - 1, bottom + 3, palette["top"])
            part.rect(mid - 1, bottom + 1, mid, bottom + 3, shade(palette["top"], 0.6))
            part.put(x0 + 1, bottom + 3, palette["facing"])
            part.put(x1 - 1, bottom + 3, palette["facing"])
        else:
            part.rect(mid - 1, top + rig.torso_h // 2 - 1, mid, top + rig.torso_h // 2, palette["brass"])
    elif look.top == "long_coat":
        part.rect(mid - 2, top, mid + 1, top, palette["facing"])
        part.rect(x0, waist, x1, waist + 1, palette["belt"])
        if not is_back:
            for y in range(top + 3, waist, 3):
                part.put(mid - 3, y, palette["facing"])
                part.put(mid + 2, y, palette["facing"])
            part.rect(mid - 1, waist, mid, waist + 1, palette["facing"])
    elif look.top == "shirt":
        paint_ragged_hem(part, look, x0, x1, bottom)
        part.rect(x0 + 2, top + 7, x0 + 3, top + 8, shade(palette["top"], 0.8))
    elif look.top == "waistcoat":
        part.rect(x0, bottom, x1, bottom, palette["sleeve"])
        if not is_back:
            part.rect(mid - 1, top, mid, bottom, palette["sleeve"])
            part.rect(mid - 1, top, mid, top, palette["skin"])
        for x in (x0, x0 + 3, x1 - 4, x1):
            part.erase(x, bottom)
    body.stamp(part)


def draw_facing_overlay(body, look, top, is_back):
    rig, palette = look.rig, look.palette
    x0 = rig.centre - rig.torso_w // 2
    x1 = x0 + rig.torso_w - 1
    mid = rig.centre
    part = body.blank()
    if look.top == "poncho":
        part.trapezoid(top, top + 9, (mid - 4, mid + 3), (x0 - 3, x1 + 3), palette["poncho"])
        for row in range(1, 4):
            part.rect(x0 - 3 + row * 3, top + 9 + row, x1 + 3 - row * 3, top + 9 + row, palette["poncho"])
        part.recolour(0, top + 6, part.width, top + 7, palette["stripe"])
        if not is_back:
            part.rect(mid - 1, top, mid, top + 1, palette["skin"])
    elif look.top == "shawl":
        shawl = palette["shawl"]
        if is_back:
            part.trapezoid(top, top + 9, (x0 - 2, x1 + 2), (mid - 1, mid), shawl)
            part.put(mid - 1, top + 10, shawl)
        else:
            part.rect(x0 - 2, top, x1 + 2, top + 6, shawl)
            part.rect(mid - 2, top, mid + 1, top, palette["skin"])
            part.rect(mid - 1, top + 1, mid, top + 1, palette["skin"])
            part.segment((x1, top + 1), (x0 + 3, top + 6), 1, shade(shawl, 0.7))
            part.rect(x0, top + 7, x0 + 3, top + 10, shawl)
            part.put(x0, top + 11, shawl)
            part.put(x0 + 2, top + 11, shawl)
    body.stamp(part)


def draw_facing_drape(body, look, top, sway):
    rig, palette = look.rig, look.palette
    x0 = rig.centre - rig.torso_w // 2
    x1 = x0 + rig.torso_w - 1
    start, end = drape_rows(look)
    start += top - rig.torso_top
    inset, flare = {"skirt": (-1, 2), "cloak": (2, 2), "tails": (0, 1)}[look.drape]
    part = body.blank()
    part.trapezoid(start, end, (x0 - inset, x1 + inset),
                   (rig.centre - rig.leg_w - flare + sway, rig.centre + rig.leg_w - 1 + flare + sway),
                   palette["drape"])
    seam = shade(palette["drape"], 0.7)
    if look.drape == "skirt":
        part.recolour(0, end - 1, part.width, end - 1, seam)
    else:
        part.recolour(rig.centre - 1, start + 2, rig.centre - 1, end, seam)
    body.stamp(part)


def draw_epaulettes(body, look, positions, top):
    gold = look.palette["facing"]
    part = body.blank()
    for left in positions:
        part.rect(left, top - 1, left + 4, top, gold)
        for x in range(left, left + 5, 2):
            part.put(x, top + 1, gold)
    body.stamp(part)


def build_facing(look, pose, is_back):
    """Front view; the back view is built the same way and mirrored so right-hand items swap sides."""
    rig = look.rig
    body = Layer(rig.width, rig.height)
    top = rig.torso_top + pose.bob
    x0 = rig.centre - rig.torso_w // 2
    x1 = x0 + rig.torso_w - 1
    is_carrying = look.carry_hand is not None
    is_covered = look.top in COVERED_ARMS

    # A foot stepping away from the camera sits higher on screen.
    away = 1 if is_back else -1
    for index, (reach, lift) in enumerate((pose.near_leg, pose.far_leg)):
        column = rig.centre - rig.leg_w + index * rig.leg_w + rig.leg_w // 2
        part = body.blank()
        part.segment((column, rig.hip_y), (column, rig.ground - lift - (reach * away >= 2)), rig.leg_w,
                     leg_colours(look))
        body.stamp(part)

    draw_facing_torso(body, look, top, is_back)
    if look.drape:
        # The hem swings toward the leg that steps forward, so long garments still read as walking.
        draw_facing_drape(body, look, top, (pose.far_leg[0] >= 2) - (pose.near_leg[0] >= 2))

    near_x, far_x = x0 - 1, x1 + rig.arm_w // 2
    near_raise = 0 if is_carrying else 2 * (pose.near_hand[0] > 0.2)
    far_raise = 2 * (pose.far_hand[0] > 0.2)
    near_hand = (near_x, top + 1 + rig.arm_len - near_raise)
    if look.weapon and is_carrying:
        draw_weapon(body, look.weapon, (near_x - 1, near_hand[1]), look.carry_angles[1])
    draw_arm(body, look, (near_x, top + 1), near_hand, is_bandaged="bandage" in look.features)
    if look.top != "cloak":
        draw_arm(body, look, (far_x, top + 1), (far_x, top + 1 + rig.arm_len - far_raise))
    if is_covered:
        draw_facing_overlay(body, look, top, is_back)
    if "epaulettes" in look.features:
        draw_epaulettes(body, look, (x0 - 2, x1 - 2), top)

    stoop = "stooped" in look.features
    draw_head(body, look, "back" if is_back else "front", rig.centre - rig.head_w // 2,
              rig.head_top + pose.bob + stoop)
    if "lantern" in look.features:
        draw_lantern(body, look, near_hand)
    return body.flipped() if is_back else body


def draw_side_leg(body, look, pose, leg, tint):
    rig = look.rig
    reach, lift = leg
    foot_x, foot_y = rig.centre + reach, rig.ground - lift
    part = body.blank()
    part.segment((rig.centre + pose.lean, rig.hip_y), (foot_x, foot_y), rig.leg_w, leg_colours(look, tint))
    toe_x = foot_x - rig.leg_w // 2 + rig.leg_w
    part.rect(toe_x, foot_y - 1, toe_x + (rig.leg_w > 5), foot_y, shade(look.palette["shoes"], tint))
    body.stamp(part)


def draw_side_torso(body, look, cx, top):
    rig, palette = look.rig, look.palette
    x0 = cx - rig.torso_side_w // 2
    x1 = x0 + rig.torso_side_w - 1
    bottom = top + rig.torso_h + 1
    waist = bottom - 5
    part = body.blank()
    part.rect(x0, top, x1, bottom, palette["top"])
    part.erase(x0, top)
    part.erase(x1, top)
    if look.top == "coat":
        part.rect(x0, waist, x1, waist + 1, palette["accent"])
        part.rect(x0, waist + 2, x0 + 1, waist + 6, palette["accent"])
    elif look.top == "uniform":
        part.rect(x1 - 2, top, x1, top + 1, palette["facing"])
        part.segment((x1 - 1, top + 2), (x0 + 1, bottom - 3), 2, palette["belt"])
        part.rect(x0 - 1, bottom - 6, x0 + 1, bottom - 4, palette["hat"])
        part.rect(x0 - 1, bottom + 1, x0 + 1, bottom + 3, palette["top"])
        part.put(x0 - 1, bottom + 3, palette["facing"])
    elif look.top == "long_coat":
        part.rect(x1 - 2, top, x1, top, palette["facing"])
        for y in range(top + 3, waist, 3):
            part.put(x1 - 1, y, palette["facing"])
        part.rect(x0, waist, x1, waist + 1, palette["belt"])
        part.rect(x1, waist, x1, waist + 1, palette["facing"])
    elif look.top == "shirt":
        paint_ragged_hem(part, look, x0, x1, bottom)
        part.rect(x0 + 1, top + 8, x0 + 2, top + 9, shade(palette["top"], 0.8))
    elif look.top == "waistcoat":
        part.rect(x0, bottom, x1, bottom, palette["sleeve"])
        part.rect(x1 - 1, top + 1, x1, bottom, palette["sleeve"])
        for x in (x0, x0 + 3, x1 - 2):
            part.erase(x, bottom)
    body.stamp(part)


def draw_side_overlay(body, look, cx, top):
    rig, palette = look.rig, look.palette
    x0 = cx - rig.torso_side_w // 2
    x1 = x0 + rig.torso_side_w - 1
    part = body.blank()
    if look.top == "poncho":
        part.trapezoid(top, top + 11, (x0 + 1, x1 - 1), (x0 - 3, x1 + 3), palette["poncho"])
        part.recolour(0, top + 8, part.width, top + 9, palette["stripe"])
    elif look.top == "shawl":
        part.rect(x0 - 1, top, x1, top + 6, palette["shawl"])
        part.rect(x0 - 1, top + 7, x0 + 1, top + 10, palette["shawl"])
        part.put(x0 - 1, top + 11, palette["shawl"])
        part.put(x0 + 1, top + 11, palette["shawl"])
    body.stamp(part)


def draw_side_drape(body, look, pose, cx, top):
    rig, palette = look.rig, look.palette
    x0 = cx - rig.torso_side_w // 2
    x1 = x0 + rig.torso_side_w - 1
    start, end = drape_rows(look)
    start += top - rig.torso_top
    # The hem follows the legs it covers, in proportion to how far down it hangs.
    coverage = (end - rig.hip_y) / (rig.ground - rig.hip_y)
    reaches = (pose.near_leg[0], pose.far_leg[0])
    hem_centre = rig.centre + pose.lean * (1 - coverage)
    half = rig.leg_w // 2 + 2
    part = body.blank()
    part.trapezoid(start, end, (x0 - (look.drape == "cloak"), x1 + (look.drape == "cloak")),
                   (nearest(hem_centre + min(reaches) * coverage) - half,
                    nearest(hem_centre + max(reaches) * coverage) + half), palette["drape"])
    if look.drape == "skirt":
        part.recolour(0, end - 1, part.width, end - 1, shade(palette["drape"], 0.7))
    body.stamp(part)


def build_side(look, pose):
    rig = look.rig
    body = Layer(rig.width, rig.height)
    cx = rig.centre + pose.lean
    top = rig.torso_top + pose.bob
    shoulder = (cx, top + 1)
    is_armed = look.weapon is not None and pose.weapon_angle is not None
    is_carrying = look.carry_hand is not None and not is_armed
    is_covered = look.top in COVERED_ARMS
    is_loose = pose.loose_weapon_angle is not None

    holds_carry = is_carrying and not is_loose
    near_hand = hand_from(shoulder, look.carry_hand if holds_carry else pose.near_hand, rig.arm_len)
    if is_armed and pose.weapon_to_edge:
        near_hand = (rig.width - 1 - nearest((1 - pose.weapon_grip) * look.weapon.length), near_hand[1])
    is_bandaged = "bandage" in look.features

    if look.top != "cloak":
        draw_arm(body, look, shoulder, hand_from(shoulder, pose.far_hand, rig.arm_len), FAR_SHADE)
    draw_side_leg(body, look, pose, pose.far_leg, FAR_SHADE)
    draw_side_leg(body, look, pose, pose.near_leg, 1.0)
    draw_side_torso(body, look, cx, top)
    if look.drape:
        draw_side_drape(body, look, pose, cx, top)
    if is_covered:
        draw_arm(body, look, shoulder, near_hand, is_bandaged=is_bandaged)
        draw_side_overlay(body, look, cx, top)

    stoop = "stooped" in look.features
    draw_head(body, look, "side", cx - rig.head_w // 2 + 1 + pose.head_shift + stoop,
              rig.head_top + pose.bob + stoop)
    if is_armed:
        draw_weapon(body, look.weapon, near_hand, pose.weapon_angle, pose.weapon_grip)
    elif is_carrying and look.weapon:
        draw_weapon(body, look.weapon, near_hand, pose.loose_weapon_angle if is_loose else look.carry_angles[0])
    if not is_covered:
        draw_arm(body, look, shoulder, near_hand, is_bandaged=is_bandaged)
    if "epaulettes" in look.features:
        draw_epaulettes(body, look, (cx - 2,), top)
    if "lantern" in look.features:
        draw_lantern(body, look, near_hand)
    return body


def build_defeated(look):
    """Lying on the back, head to the left, spanning the whole canvas width."""
    rig, palette = look.rig, look.palette
    body = Layer(rig.width, rig.height)
    ground = rig.ground
    hat_w = 4 if look.hat in ("shako", "bicorne") else 0
    head_x1 = hat_w + rig.head_h - 4
    legs_x0 = rig.width - rig.leg_h + 2
    part = body.blank()
    part.rect(legs_x0, ground - 3, rig.width - 1, ground, palette["trousers"])
    part.rect(rig.width - 1 - look.foot_rows, ground - 3, rig.width - 1, ground, palette["shoes"])
    part.rect(rig.width - 2, ground - 5, rig.width - 1, ground, palette["shoes"])
    body.stamp(part)

    part = body.blank()
    part.rect(head_x1 + 1, ground - 4, legs_x0 + 1, ground, palette["top"])
    part.rect(legs_x0 - 1, ground - 4, legs_x0, ground, palette.get("accent") or palette["belt"])
    body.stamp(part)

    part = body.blank()
    part.segment((head_x1 + 3, ground - 2), (legs_x0 - 3, ground - 1), 2, arm_colours(look))
    body.stamp(part)

    part = body.blank()
    part.rect(hat_w, ground - 5, head_x1, ground, palette["skin"])
    part.rect(hat_w, ground - 5, hat_w + 1, ground, palette["hair"])
    part.rect(hat_w, ground - 1, head_x1 - 1, ground, palette["hair"])
    part.put(head_x1 - 2, ground - 4, EYE)
    part.put(head_x1 - 1, ground - 6, palette["skin"])
    part.erase(hat_w, ground - 5)
    part.erase(head_x1, ground - 5)
    if hat_w:
        part.rect(0, ground - 5, hat_w - 1, ground - 1, palette["hat"])
        part.rect(0, ground - 5, 0, ground - 1, palette["facing"])
    body.stamp(part)
    return body


def render_frames(look):
    for direction in DIRECTIONS:
        for name, pose in POSES.items():
            layer = build_side(look, pose) if direction == "side" else build_facing(look, pose, direction == "back")
            yield f"{look.name}_{direction}_{name}", layer.to_image()
    for name, pose in look.fight_poses.items():
        yield f"{look.name}_side_{name}", build_side(look, pose).to_image()
    if look.fight_poses:
        yield f"{look.name}_side_defeated_0", build_defeated(look).to_image()


def validate(name, image, rig):
    pixels = np.asarray(image)
    assert image.size == (rig.width, rig.height), f"{name}: canvas is {image.size}"
    opaque = pixels[..., 3] == 255
    assert opaque.sum() >= MIN_OPAQUE_PIXELS, f"{name}: only {opaque.sum()} opaque pixels"
    if "defeated" in name:
        return
    centre = rig.width // 2
    feet = opaque[-1, centre - FOOT_CENTRE_TOLERANCE:centre + FOOT_CENTRE_TOLERANCE]
    assert feet.any(), f"{name}: no feet on the bottom row near the centre"


def write_contact_sheet(path, rows):
    scale, margin, label_h = 4, 96, 14
    cell_w = HEAVY.width * scale + 8
    cell_h = HEAVY.height * scale + label_h + 6
    columns = max(len(frames) for _, frames in rows)
    sheet = Image.new("RGBA", (margin + columns * cell_w, len(rows) * cell_h), (88, 94, 108, 255))
    draw = ImageDraw.Draw(sheet)
    for row, (label, frames) in enumerate(rows):
        y = row * cell_h
        draw.text((4, y + cell_h // 2), label, fill=(255, 255, 255, 255))
        for column, (name, image) in enumerate(frames):
            big = image.resize((image.width * scale, image.height * scale), Image.NEAREST)
            x = margin + column * cell_w
            sheet.alpha_composite(big, (x, y + cell_h - label_h - big.height))
            draw.text((x, y + cell_h - label_h + 1), name.split("_", 2)[2], fill=(230, 230, 230, 255))
    path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(path)


def main():
    if len(sys.argv) not in (2, 3):
        sys.exit(__doc__)
    project_root = Path(sys.argv[1])
    if not (project_root / "Assets").is_dir():
        sys.exit(f"{project_root} is not a Unity project root (no Assets folder)")
    characters_dir = project_root / "Assets" / "_Project" / "2D" / "Characters"

    sheet_rows = []
    frame_count = 0
    for look in LOOKS:
        folder = characters_dir / look.folder
        folder.mkdir(parents=True, exist_ok=True)
        frames = list(render_frames(look))
        for name, image in frames:
            validate(name, image, look.rig)
            image.save(folder / f"{name}.png")
        frame_count += len(frames)
        for direction in DIRECTIONS:
            prefix = f"{look.name}_{direction}_"
            sheet_rows.append((f"{look.name} {direction}", [frame for frame in frames if frame[0].startswith(prefix)]))
    print(f"wrote {frame_count} frames for {len(LOOKS)} characters to {characters_dir}")

    if len(sys.argv) == 3:
        write_contact_sheet(Path(sys.argv[2]), sheet_rows)
        print(f"wrote contact sheet to {sys.argv[2]}")


if __name__ == "__main__":
    main()
