#!/usr/bin/env python3
"""Pixel art levels designed as strokes: painting the strokes in order makes the
picture, and they are also the recorded solution of the level.

    python3 Tools/levels/designs.py preview [level...]
    python3 Tools/levels/designs.py write [level...] [--force]

preview prints the pictures as letters, with . for white. write saves them in
Assets/Resources/Levels, but skips levels that already exist unless --force is
given, as that would undo changes made in the Levels window (star limits,
tutorial). The star limits are the number of strokes, +1 and +2.

Each design is checked: every stroke must be a valid outline, every stroke must
change the picture, and there are at most 8 colors. Cells that stay white need
no stroke. Run the Unity tests afterwards: they replay every solution with the
real rules.
"""
import os
import sys

from outline import check_stroke, diamond, octagon, rect, shape

LEVELS_FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Levels")
MAX_COLORS = 8

# The colors that designs can use, as RGB.
C = {
    "white": (255, 255, 255), "black": (33, 33, 33), "grey": (158, 158, 158), "darkgrey": (97, 97, 97),
    "red": (229, 57, 53), "darkred": (183, 28, 28), "pink": (248, 187, 208), "orange": (251, 140, 0),
    "yellow": (253, 216, 53), "sand": (245, 222, 179), "brown": (109, 76, 65), "lightbrown": (161, 136, 127),
    "green": (76, 175, 80), "darkgreen": (46, 125, 50), "lime": (192, 202, 51), "sky": (129, 212, 250),
    "blue": (30, 136, 229), "navy": (26, 35, 126), "purple": (142, 36, 170), "teal": (0, 150, 136),
    "cream": (255, 248, 225), "darkorange": (230, 81, 0), "violet": (186, 104, 200), "plum": (74, 20, 140),
    "rose": (240, 98, 146),
}

LEVELS = {}

def level(name, w, h, strokes):
    LEVELS[name] = (w, h, strokes)

def render(name):
    w, h, strokes = LEVELS[name]
    grid = {(x, y): "white" for x in range(w) for y in range(h)}
    for color, corners in strokes:
        check_stroke(corners, w, h, f"{name} {color}")
        for c in shape(corners, w, h):
            grid[c] = color
    # Every stroke must matter: without it the picture changes.
    for skip in range(len(strokes)):
        other = {(x, y): "white" for x in range(w) for y in range(h)}
        for i, (color, corners) in enumerate(strokes):
            if i != skip:
                for c in shape(corners, w, h):
                    other[c] = color
        if other == grid:
            raise SystemExit(f"{name}: stroke {skip + 1} ({strokes[skip][0]}) changes nothing")
    return grid

def preview(name):
    w, h, strokes = LEVELS[name]
    grid = render(name)
    used = sorted(set(grid.values()), key=lambda c: list(grid.values()).index(c))
    letters = {c: chr(ord("A") + i) for i, c in enumerate(u for u in used if u != "white")}
    letters["white"] = "."
    print(f"== {name}  {w}x{h}  {len(strokes)} strokes  " + ", ".join(f"{l}={c}" for c, l in letters.items()))
    for y in reversed(range(h)):
        print(" ".join(letters[grid[(x, y)]] for x in range(w)))

def to_json(name):
    w, h, strokes = LEVELS[name]
    grid = render(name)
    palette = []
    for color, _ in strokes:
        if color not in palette:
            palette.append(color)
    if any(grid[c] == "white" for c in grid) and "white" not in palette:
        palette.append("white")
    if len(palette) > MAX_COLORS:
        raise SystemExit(f"{name}: {len(palette)} colors, but the maximum is {MAX_COLORS}")
    n = len(strokes)

    def color_json(c):
        r, g, b = C[c]
        return '{"r":%s,"g":%s,"b":%s,"a":1.0}' % tuple(repr(v / 255) for v in (r, g, b))

    rows = [", ".join(str(palette.index(grid[(x, y)])) for x in range(w)) for y in range(h)]
    solution = ['{"color":%d,"corners":[%s]}' % (palette.index(color), ",".join('{"x":%d,"y":%d}' % c for c in corners))
                for color, corners in strokes]

    def lst(lines):
        return "[\n\t\t" + ",\n\t\t".join(lines) + "\n\t]"

    return ("{\n" + f"\t\"width\": {w},\n\t\"height\": {h},\n\t\"stars\": [{n}, {n + 1}, {n + 2}],\n"
            + f"\t\"colors\": {lst([color_json(c) for c in palette])},\n"
            + f"\t\"grid\": {lst(rows)},\n\t\"solution\": {lst(solution)}\n" + "}\n")


# ---- Designs, by file name. Coordinates are cells, with (0, 0) at the bottom left. ----

level("06 Heart", 11, 10, [
    ("pink", rect(0, 0, 10, 9)),
    ("red", [(5, 0), (10, 5), (10, 7), (8, 9), (2, 9), (0, 7), (0, 5)]),
    ("pink", [(4, 9), (6, 9), (5, 8)]),
])

level("08 Fish", 12, 8, [
    ("blue", rect(0, 0, 11, 7)),
    ("orange", [(1, 4), (4, 1), (6, 1), (8, 3), (8, 4), (6, 6), (3, 6)]),
    ("orange", [(9, 2), (10, 1), (10, 6), (9, 5)]),
    ("white", rect(3, 4, 4, 5)),
])

level("09 Pine Tree", 9, 11, [
    ("sky", rect(0, 0, 8, 10)),
    ("darkgreen", [(0, 2), (8, 2), (4, 6)]),
    ("darkgreen", [(1, 4), (7, 4), (4, 7)]),
    ("darkgreen", [(2, 6), (6, 6), (4, 8)]),
    ("brown", rect(3, 0, 5, 1)),
    ("yellow", diamond(4, 9, 1)),
])

# A solution found by solve.py.
level("11 Tulip", 11, 13, [
    ("red", [(0, 0), (8, 8), (8, 12), (0, 4)]),
    ("red", [(0, 1), (6, 1), (6, 9), (3, 12), (0, 9)]),
    ("green", [(0, 5), (5, 0), (6, 0), (6, 10), (0, 10)]),
    ("green", [(0, 1), (5, 1), (9, 5), (0, 5)]),
    ("white", [(0, 0), (4, 4), (4, 9), (1, 12), (0, 12)]),
    ("red", [(3, 8), (4, 7), (7, 7), (8, 8), (8, 10), (6, 12), (5, 12), (3, 10)]),
])

level("12 Ice Cream", 9, 12, [
    ("pink", octagon(1, 4, 7, 9, 2)),
    ("sand", [(0, 4), (8, 4), (4, 0)]),
    ("red", diamond(4, 10, 1)),
])

level("13 Envelope", 11, 9, [
    ("sand", rect(0, 0, 10, 8)),
    ("lightbrown", [(0, 8), (10, 8), (5, 3)]),
    ("red", diamond(5, 3, 1)),
])

level("14 Sun", 11, 11, [
    ("sky", rect(0, 0, 10, 10)),
    ("orange", rect(2, 2, 8, 8)),
    ("orange", diamond(5, 5, 5)),
    ("yellow", octagon(3, 3, 7, 7, 1)),
])

level("15 Gift", 11, 11, [
    ("red", rect(0, 0, 10, 7)),
    ("yellow", rect(4, 0, 6, 7)),
    ("yellow", rect(0, 3, 10, 4)),
    ("yellow", [(2, 8), (4, 8), (2, 10)]),
    ("yellow", [(6, 8), (8, 8), (8, 10)]),
])

level("16 Mushroom", 11, 10, [
    ("sand", rect(3, 0, 7, 4)),
    ("red", [(0, 4), (10, 4), (10, 6), (7, 9), (3, 9), (0, 6)]),
    ("white", rect(2, 6, 3, 7)),
    ("white", rect(6, 7, 7, 8)),
])

# A solution found by solve.py.
level("17 Mug", 12, 10, [
    ("blue", [(1, 5), (11, 5), (11, 6), (1, 6)]),
    ("grey", [(1, 3), (7, 9), (4, 9), (1, 6)]),
    ("blue", [(8, 2), (11, 2), (11, 5)]),
    ("blue", [(1, 0), (8, 0), (8, 7), (1, 7)]),
    ("brown", [(2, 6), (7, 6), (7, 7), (2, 7)]),
])

level("18 Watermelon", 15, 8, [
    ("green", [(0, 7), (14, 7), (14, 6), (8, 0), (6, 0), (0, 6)]),
    ("red", [(1, 7), (13, 7), (8, 2), (6, 2)]),
    ("black", [(4, 6), (5, 6), (4, 5)]),
    ("black", [(9, 6), (10, 6), (10, 5)]),
    ("black", [(7, 4), (8, 4), (7, 3)]),
])

level("19 Pyramid", 15, 11, [
    ("sky", rect(0, 2, 14, 10)),
    ("sand", rect(0, 0, 14, 2)),
    ("yellow", [(1, 2), (13, 2), (7, 8)]),
    ("orange", [(7, 2), (13, 2), (7, 8)]),
    ("yellow", octagon(10, 7, 13, 10, 1)),
])

# A solution found by solve.py.
level("20 Butterfly", 15, 11, [
    ("purple", [(0, 3), (3, 0), (8, 5), (3, 10), (0, 10)]),
    ("purple", [(6, 5), (11, 0), (14, 3), (14, 10), (11, 10)]),
    ("pink", [(9, 7), (11, 5), (13, 7), (11, 9)]),
    ("pink", [(1, 7), (3, 5), (5, 7), (3, 9)]),
    ("black", [(6, 1), (8, 1), (8, 8), (7, 9), (6, 8)]),
])

level("21 Mountain", 15, 11, [
    ("sky", rect(0, 0, 14, 10)),
    ("darkgrey", [(5, 1), (14, 1), (14, 2), (10, 6)]),
    ("grey", [(0, 1), (12, 1), (6, 7)]),
    ("white", [(4, 5), (8, 5), (6, 7)]),
    ("green", rect(0, 0, 14, 1)),
    ("yellow", octagon(1, 7, 4, 10, 1)),
])

# A solution found by solve.py.
level("22 Cat", 13, 12, [
    ("orange", [(2, 1), (3, 0), (9, 0), (11, 2), (11, 11), (2, 2)]),
    ("orange", [(1, 2), (3, 0), (9, 0), (10, 1), (10, 2), (1, 11)]),
    ("green", [(3, 4), (9, 4), (9, 5), (3, 5)]),
    ("orange", [(5, 0), (7, 0), (7, 8), (5, 8)]),
    ("pink", [(5, 3), (6, 2), (7, 3)]),
])

level("23 Car", 15, 8, [
    ("red", rect(0, 1, 14, 4)),
    ("red", [(2, 4), (11, 4), (8, 7), (5, 7)]),
    ("sky", [(4, 4), (6, 4), (6, 6)]),
    ("sky", [(8, 4), (10, 4), (8, 6)]),
    ("black", octagon(2, 0, 5, 3, 1)),
    ("black", octagon(9, 0, 12, 3, 1)),
    ("yellow", rect(13, 3, 14, 4)),
])

level("24 Rocket", 11, 14, [
    ("navy", rect(0, 0, 10, 13)),
    ("white", [(3, 2), (7, 2), (7, 9), (5, 11), (3, 9)]),
    ("red", [(1, 1), (3, 1), (3, 3)]),
    ("red", [(7, 1), (9, 1), (7, 3)]),
    ("blue", diamond(5, 7, 1)),
    ("orange", [(4, 1), (6, 1), (5, 0)]),
])

level("25 Robot", 13, 13, [
    ("darkgrey", rect(0, 4, 12, 6)),
    ("grey", rect(1, 0, 11, 9)),
    ("grey", rect(5, 9, 7, 10)),
    ("sky", rect(3, 5, 5, 7)),
    ("sky", rect(7, 5, 9, 7)),
    ("darkgrey", rect(3, 1, 9, 2)),
    ("red", rect(5, 11, 7, 12)),
])

level("26 Rainbow", 15, 9, [
    ("sky", rect(0, 0, 14, 8)),
    ("red", [(0, 0), (14, 0), (14, 4), (10, 8), (4, 8), (0, 4)]),
    ("orange", [(1, 0), (13, 0), (13, 4), (10, 7), (4, 7), (1, 4)]),
    ("yellow", [(2, 0), (12, 0), (12, 4), (10, 6), (4, 6), (2, 4)]),
    ("green", [(3, 0), (11, 0), (11, 4), (10, 5), (4, 5), (3, 4)]),
    ("blue", rect(4, 0, 10, 4)),
    ("sky", rect(5, 0, 9, 3)),
])

level("27 Castle", 13, 12, [
    ("sky", rect(0, 0, 12, 11)),
    ("grey", rect(0, 0, 12, 9)),
    ("sky", rect(5, 7, 7, 9)),
    ("red", [(0, 9), (4, 9), (2, 11)]),
    ("red", [(8, 9), (12, 9), (10, 11)]),
    ("brown", [(5, 0), (7, 0), (7, 3), (6, 4), (5, 3)]),
    ("navy", rect(1, 5, 2, 6)),
    ("navy", rect(10, 5, 11, 6)),
])

level("28 Owl", 11, 12, [
    ("brown", rect(1, 0, 9, 11)),
    ("white", [(3, 10), (7, 10), (8, 11), (2, 11)]),
    ("sand", octagon(3, 0, 7, 5, 1)),
    ("yellow", octagon(1, 5, 4, 8, 1)),
    ("yellow", octagon(6, 5, 9, 8, 1)),
    ("black", rect(2, 6, 3, 7)),
    ("black", rect(7, 6, 8, 7)),
    ("orange", [(4, 6), (6, 6), (5, 5)]),
])

# A solution found by solve.py.
level("29 Snowman", 11, 15, [
    ("sky", [(0, 1), (10, 1), (10, 14), (0, 14)]),
    ("white", [(1, 3), (9, 3), (9, 5), (1, 5)]),
    ("black", [(2, 2), (4, 0), (6, 0), (8, 2), (8, 12), (6, 14), (4, 14), (2, 12)]),
    ("white", [(2, 2), (4, 0), (6, 0), (8, 2), (8, 10), (2, 10)]),
    ("orange", [(4, 8), (5, 7), (6, 8)]),
    ("black", [(6, 9), (7, 9), (7, 14), (6, 14)]),
    ("black", [(3, 9), (4, 9), (4, 14), (3, 14)]),
])

level("30 Lighthouse", 13, 15, [
    ("sky", rect(0, 0, 12, 14)),
    ("blue", rect(0, 0, 12, 2)),
    ("red", [(4, 3), (8, 3), (8, 10), (4, 10)]),
    ("white", rect(4, 5, 8, 6)),
    ("white", rect(4, 8, 8, 9)),
    ("yellow", rect(5, 11, 7, 12)),
    ("red", [(4, 13), (8, 13), (7, 14), (5, 14)]),
])

level("31 Penguin", 11, 14, [
    ("sky", rect(0, 2, 10, 13)),
    ("black", octagon(1, 2, 9, 13, 3)),
    ("white", octagon(3, 3, 7, 9, 1)),
    ("white", rect(3, 10, 4, 11)),
    ("white", rect(6, 10, 7, 11)),
    ("orange", [(4, 9), (6, 9), (5, 8)]),
    ("orange", rect(2, 1, 4, 2)),
    ("orange", rect(6, 1, 8, 2)),
])


level("32 Moon", 11, 11, [
    ("navy", rect(0, 0, 10, 10)),
    ("yellow", octagon(0, 1, 7, 8, 2)),
    ("navy", octagon(2, 3, 9, 10, 2)),
    ("yellow", diamond(9, 4, 1)),
    ("yellow", diamond(6, 8, 1)),
])

level("33 Key", 15, 7, [
    ("yellow", octagon(0, 0, 6, 6, 2)),
    ("white", diamond(3, 3, 1)),
    ("yellow", rect(6, 3, 14, 4)),
    ("yellow", rect(9, 0, 14, 2)),
    ("white", rect(11, 0, 12, 1)),
])

level("34 Pencil", 15, 7, [
    ("yellow", rect(3, 0, 11, 6)),
    ("orange", rect(3, 2, 10, 4)),
    ("sand", [(11, 0), (14, 3), (11, 6)]),
    ("black", [(13, 2), (14, 3), (13, 4)]),
    ("grey", rect(2, 0, 3, 6)),
    ("pink", rect(0, 0, 1, 6)),
])

# The stems are one cell wide: a green triangle with a white one inside.
level("35 Cherries", 11, 11, [
    ("red", octagon(0, 0, 4, 4, 1)),
    ("red", octagon(6, 0, 10, 4, 1)),
    ("darkgreen", [(2, 5), (8, 5), (5, 8)]),
    ("white", [(3, 5), (7, 5), (5, 7)]),
    ("green", [(5, 9), (7, 9), (8, 10), (6, 10)]),
])

level("36 Hourglass", 9, 11, [
    ("brown", rect(0, 0, 8, 1)),
    ("brown", rect(0, 9, 8, 10)),
    ("sky", [(1, 8), (7, 8), (4, 5)]),
    ("sky", [(1, 2), (7, 2), (4, 5)]),
    ("sand", [(1, 2), (7, 2), (6, 3), (2, 3)]),
    ("sand", [(3, 6), (5, 6), (4, 5)]),
])

# The wick is one cell: the candle covers the rest of its triangle.
level("37 Candle", 9, 14, [
    ("navy", rect(0, 0, 8, 13)),
    ("black", [(3, 7), (5, 7), (4, 8)]),
    ("cream", rect(2, 2, 6, 7)),
    ("brown", rect(0, 0, 8, 1)),
    ("orange", diamond(4, 11, 2)),
    ("yellow", diamond(4, 11, 1)),
])

# The ring goes behind the planet at the top and in front of it at the bottom.
# A shorter solution found by solve.py.
level("38 Saturn", 15, 13, [
    ("navy", [(0, 0), (14, 0), (14, 12), (0, 12)]),
    ("sand", [(0, 6), (6, 0), (8, 0), (14, 6), (8, 12), (6, 12)]),
    ("orange", [(2, 3), (5, 0), (9, 0), (12, 3)]),
    ("orange", [(2, 6), (3, 5), (11, 5), (12, 6), (12, 9), (9, 12), (5, 12), (2, 9)]),
])

level("39 Ladybug", 12, 11, [
    ("green", rect(0, 0, 11, 10)),
    ("red", octagon(1, 0, 10, 8, 2)),
    ("black", rect(2, 2, 9, 3)),
    ("black", rect(2, 5, 9, 6)),
    ("red", rect(4, 2, 7, 6)),
    ("black", rect(5, 0, 6, 8)),
    ("black", [(4, 8), (7, 8), (8, 9), (8, 10), (3, 10), (3, 9)]),
])

level("40 Bee", 14, 10, [
    ("sky", rect(0, 0, 13, 9)),
    ("white", octagon(3, 5, 7, 9, 1)),
    ("white", octagon(7, 5, 11, 9, 1)),
    ("yellow", octagon(1, 1, 12, 7, 2)),
    ("black", rect(5, 1, 6, 7)),
    ("black", rect(9, 1, 10, 7)),
    ("black", [(1, 3), (1, 5), (0, 4)]),
])

# Two links: each passes through the other's hole.
level("41 Chain", 13, 9, [
    ("grey", rect(0, 0, 8, 6)),
    ("white", rect(2, 2, 6, 4)),
    ("orange", rect(4, 2, 12, 8)),
    ("white", rect(6, 4, 10, 6)),
    ("grey", [(7, 4), (8, 4), (8, 6), (6, 6), (6, 5)]),
    ("grey", rect(4, 5, 5, 6)),
])

# A J-shaped handle, one cell wide, cut out of a wider one.
# A shorter solution found by solve.py.
level("42 Umbrella", 13, 13, [
    ("brown", [(0, 0), (12, 0), (12, 12), (0, 12)]),
    ("sky", [(0, 6), (6, 0), (12, 0), (12, 12), (0, 12)]),
    ("brown", [(6, 0), (11, 0), (6, 5)]),
    ("red", [(0, 6), (12, 6), (12, 8), (9, 11), (3, 11), (0, 8)]),
    ("sky", [(0, 0), (3, 0), (3, 6), (2, 7), (0, 5)]),
    ("sky", [(7, 0), (12, 0), (12, 5), (10, 7), (7, 4)]),
    ("black", [(5, 11), (7, 11), (6, 12)]),
])

level("43 Fox", 13, 11, [
    ("green", rect(0, 0, 12, 10)),
    ("orange", [(0, 6), (6, 0), (12, 6), (12, 10), (0, 10)]),
    ("green", [(3, 10), (9, 10), (6, 7)]),
    ("white", [(2, 5), (10, 5), (6, 1)]),
    ("orange", [(4, 5), (8, 5), (6, 3)]),
    ("black", [(5, 1), (7, 1), (6, 0)]),
    ("black", rect(3, 6, 4, 7)),
    ("black", rect(8, 6, 9, 7)),
])

# The light middle facet is painted over the dark lower half.
level("44 Gem", 15, 10, [
    ("navy", [(7, 0), (14, 7), (0, 7)]),
    ("blue", [(4, 7), (10, 7), (7, 4)]),
    ("blue", [(0, 7), (14, 7), (12, 9), (2, 9)]),
    ("sky", [(4, 7), (10, 7), (8, 9), (6, 9)]),
])

# The two outer leaves are the rim of a green triangle with a white one inside; the carrot top covers
# its point.
level("45 Carrot", 11, 15, [
    ("green", [(1, 14), (5, 10), (9, 14)]),
    ("white", [(3, 14), (5, 12), (7, 14)]),
    ("green", [(5, 13), (6, 14), (4, 14)]),
    ("orange", rect(3, 7, 7, 10)),
    ("orange", [(5, 0), (6, 1), (6, 6), (4, 6), (4, 1)]),
])

# Shackle is a grey shape with a white hole, the body covers its bottom.
level("46 Lock", 11, 13, [
    ("grey", octagon(1, 5, 9, 12, 3)),
    ("white", octagon(3, 6, 7, 10, 1)),
    ("yellow", rect(0, 0, 10, 7)),
    ("black", diamond(5, 5, 1)),
    ("black", [(5, 4), (7, 2), (3, 2)]),
])

# Lightning bolt zigzag from parallelograms out of the cloud.
level("47 Storm", 13, 15, [
    ("navy", rect(0, 0, 12, 14)),
    ("yellow", [(9, 12), (11, 12), (6, 7), (4, 7)]),
    ("yellow", [(5, 6), (9, 6), (5, 2)]),
    ("darkgrey", octagon(0, 9, 7, 14, 2)),
    ("darkgrey", octagon(5, 10, 12, 14, 1)),
])

# Both stems and the beam are what remains of one black rectangle.
level("48 Music Note", 13, 13, [
    ("sky", rect(0, 0, 12, 12)),
    ("black", rect(4, 3, 12, 12)),
    ("sky", rect(5, 3, 11, 10)),
    ("black", octagon(0, 0, 4, 3, 1)),
    ("black", octagon(8, 0, 12, 3, 1)),
])

# The legs are cut apart by a navy triangle.
level("49 Star", 15, 14, [
    ("navy", rect(0, 0, 14, 13)),
    ("yellow", [(7, 13), (2, 8), (12, 8)]),
    ("yellow", [(0, 9), (14, 9), (10, 5), (4, 5)]),
    ("yellow", [(1, 0), (13, 0), (7, 6)]),
    ("navy", [(4, 0), (10, 0), (7, 3)]),
])

# The cream segment lines are what is left of the cream pith after four lime wedges.
level("50 Lime", 13, 13, [
    ("darkgreen", octagon(0, 0, 12, 12, 4)),
    ("cream", octagon(1, 1, 11, 11, 3)),
    ("lime", [(6, 7), (8, 9), (8, 10), (4, 10), (4, 9)]),
    ("lime", [(5, 6), (3, 8), (2, 8), (2, 4), (3, 4)]),
    ("lime", [(6, 5), (4, 3), (4, 2), (8, 2), (8, 3)]),
    ("lime", [(7, 6), (9, 4), (10, 4), (10, 8), (9, 8)]),
])

# Pole is one cell wide: a triangle with a cream triangle cut out of it.
level("51 Lamp", 11, 13, [
    ("cream", rect(0, 0, 10, 12)),
    ("darkgrey", [(5, 2), (5, 8), (8, 5)]),
    ("cream", [(6, 3), (6, 7), (8, 5)]),
    ("brown", [(2, 0), (8, 0), (6, 2), (4, 2)]),
    ("orange", [(1, 7), (9, 7), (9, 8), (6, 11), (4, 11), (1, 8)]),
    ("yellow", [(2, 8), (8, 8), (6, 10), (4, 10)]),
])

# Swept wings are a triangle with a sky triangle cut out of it.
# A shorter solution found by solve.py.
level("52 Plane", 15, 12, [
    ("blue", [(5, 8), (9, 8), (7, 10)]),
    ("sky", [(9, 2), (11, 0), (14, 0), (14, 11), (9, 11)]),
    ("white", [(8, 7), (12, 3), (14, 3), (9, 8), (8, 8)]),
    ("sky", [(0, 0), (3, 0), (5, 2), (5, 11), (0, 11)]),
    ("white", [(0, 3), (2, 3), (6, 7), (6, 8), (5, 8)]),
])

# The one-cell diagonal shaft is what a sky triangle leaves of a brown one.
# A shorter solution found by solve.py.
level("53 Arrow", 13, 13, [
    ("red", [(0, 0), (12, 0), (12, 12), (0, 12)]),
    ("brown", [(0, 0), (9, 9), (9, 12), (0, 12)]),
    ("red", [(0, 1), (11, 12), (0, 12)]),
    ("sky", [(0, 5), (4, 5), (8, 9), (8, 10), (6, 12), (0, 12)]),
    ("sky", [(5, 0), (12, 0), (12, 6), (10, 8), (9, 8), (5, 4)]),
])

# The ribs are what is left of the dark orange body; the stem goes over the leaf.
# A shorter solution found by solve.py.
level("54 Pumpkin", 15, 13, [
    ("orange", [(0, 3), (3, 0), (11, 0), (14, 3), (14, 6), (11, 9), (3, 9), (0, 6)]),
    ("green", [(5, 4), (13, 12), (11, 12), (5, 6)]),
    ("darkorange", [(5, 0), (9, 0), (9, 8), (7, 10), (6, 10), (5, 9)]),
    ("orange", [(6, 0), (8, 0), (8, 11), (7, 12), (6, 12)]),
    ("darkgreen", [(6, 8), (8, 8), (8, 11), (7, 12), (6, 12)]),
])

# Claw notch cut.
level("55 Hammer", 13, 13, [
    ("brown", rect(5, 0, 7, 9)),
    ("darkgrey", rect(5, 0, 7, 3)),
    ("grey", [(8, 9), (8, 12), (12, 8), (12, 5)]),
    ("white", [(11, 7), (12, 6), (12, 8)]),
    ("grey", rect(1, 9, 8, 12)),
    ("darkgrey", rect(0, 8, 1, 12)),
])

# Rain streaks are a blue band with two sky bands cut out.
level("56 Raincloud", 13, 12, [
    ("sky", rect(0, 0, 12, 11)),
    ("blue", [(1, 0), (7, 0), (12, 5), (6, 5)]),
    ("sky", [(2, 0), (3, 0), (8, 5), (7, 5)]),
    ("sky", [(5, 0), (6, 0), (11, 5), (10, 5)]),
    ("grey", octagon(0, 4, 7, 9, 2)),
    ("grey", octagon(4, 5, 12, 11, 2)),
])

# The stick goes behind the lower blade.
level("57 Pinwheel", 11, 15, [
    ("brown", rect(5, 0, 6, 9)),
    ("red", [(5, 9), (5, 14), (0, 14)]),
    ("blue", [(5, 9), (0, 9), (0, 4)]),
    ("green", [(5, 9), (5, 4), (10, 4)]),
    ("orange", [(5, 9), (10, 9), (10, 14)]),
    ("yellow", diamond(5, 9, 1)),
])

# The one-cell tip and the one-cell-wide highlight are remains: a brown triangle mostly covered by the
# nut, a cream triangle mostly covered by orange.
level("58 Acorn", 11, 14, [
    ("brown", [(4, 1), (5, 0), (6, 1)]),
    ("orange", [(4, 1), (6, 1), (9, 4), (9, 7), (1, 7), (1, 4)]),
    ("cream", [(2, 3), (2, 7), (6, 7)]),
    ("orange", [(3, 3), (3, 7), (7, 7)]),
    ("darkgreen", [(5, 10), (6, 10), (7, 11), (7, 13), (6, 13), (5, 12)]),
    ("brown", [(1, 7), (9, 7), (10, 8), (10, 9), (8, 11), (2, 11), (0, 9), (0, 8)]),
])

# Both handles are one ring: a yellow frame with a white hole, the cup covers its middle.
level("59 Trophy", 13, 13, [
    ("yellow", octagon(0, 5, 12, 11, 2)),
    ("white", octagon(1, 6, 11, 10, 1)),
    ("yellow", [(2, 12), (10, 12), (10, 9), (7, 6), (5, 6), (2, 9)]),
    ("yellow", rect(5, 2, 7, 6)),
    ("brown", rect(2, 0, 10, 2)),
    ("orange", diamond(6, 9, 1)),
])

# The outline is a grey dome with a white one inside.
level("60 Igloo", 13, 10, [
    ("sky", rect(0, 2, 12, 9)),
    ("grey", [(1, 2), (11, 2), (11, 4), (8, 7), (4, 7), (1, 4)]),
    ("white", [(2, 2), (10, 2), (10, 4), (8, 6), (4, 6), (2, 4)]),
    ("grey", [(4, 2), (8, 2), (8, 4), (7, 5), (5, 5), (4, 4)]),
    ("black", [(5, 2), (7, 2), (7, 3), (6, 4), (5, 3)]),
    ("yellow", octagon(0, 6, 3, 9, 1)),
])

# The bolt starts behind the cloud.
level("61 Lightning", 11, 15, [
    ("navy", rect(0, 0, 10, 14)),
    ("yellow", [(6, 12), (10, 12), (5, 7), (1, 7)]),
    ("yellow", rect(1, 5, 9, 7)),
    ("yellow", [(6, 5), (9, 5), (4, 0), (4, 3)]),
    ("grey", [(1, 11), (9, 11), (10, 12), (9, 13), (1, 13), (0, 12)]),
    ("grey", octagon(2, 11, 7, 14, 1)),
])

# The four seeds are the tips of a yellow diamond after a red square covers its middle; a red notch
# splits the leaves.
level("62 Strawberry", 13, 13, [
    ("red", [(6, 0), (12, 6), (12, 8), (11, 9), (1, 9), (0, 8), (0, 6)]),
    ("yellow", diamond(6, 4, 3)),
    ("red", rect(4, 2, 8, 6)),
    ("green", [(1, 10), (11, 10), (9, 8), (3, 8)]),
    ("red", [(5, 8), (7, 8), (6, 9)]),
    ("darkgreen", [(5, 10), (6, 10), (7, 11), (7, 12), (6, 12), (5, 11)]),
])

# Eruption painted first, mountain covers its base.
level("63 Volcano", 15, 15, [
    ("sky", rect(0, 0, 14, 14)),
    ("grey", octagon(2, 9, 12, 14, 2)),
    ("red", [(7, 4), (13, 10), (1, 10)]),
    ("orange", [(7, 5), (11, 9), (3, 9)]),
    ("brown", [(0, 0), (14, 0), (8, 6), (6, 6)]),
    ("red", [(7, 5), (8, 5), (4, 1), (3, 1)]),
])

# The shine is the rim left of a white triangle after a red one is painted inside it.
# A shorter solution found by solve.py.
level("64 Apple", 12, 13, [
    ("red", [(0, 3), (3, 0), (11, 0), (11, 1), (3, 9), (2, 9), (0, 7)]),
    ("white", [(2, 3), (5, 0), (11, 0), (11, 6), (2, 6)]),
    ("red", [(3, 0), (4, 0), (9, 5), (3, 5)]),
    ("green", [(7, 10), (8, 9), (11, 12), (9, 12)]),
    ("red", [(6, 2), (8, 0), (11, 3), (11, 7), (9, 9), (8, 9), (6, 7)]),
    ("brown", [(5, 7), (6, 7), (6, 11), (5, 12)]),
])

# The head covers the inner half of the ears.
level("65 Panda", 13, 12, [
    ("green", rect(0, 0, 12, 11)),
    ("black", octagon(0, 7, 4, 11, 1)),
    ("black", octagon(8, 7, 12, 11, 1)),
    ("white", octagon(1, 0, 11, 9, 3)),
    ("black", [(2, 5), (3, 6), (5, 6), (5, 5), (4, 4), (2, 4)]),
    ("black", [(10, 5), (9, 6), (7, 6), (7, 5), (8, 4), (10, 4)]),
    ("black", [(5, 3), (7, 3), (6, 2)]),
])

# Lenses cut out of the frames, glints cut out of the lenses.
level("66 Glasses", 15, 8, [
    ("black", octagon(0, 1, 6, 6, 2)),
    ("black", octagon(8, 1, 14, 6, 2)),
    ("black", [(6, 5), (8, 5), (7, 4)]),
    ("sky", octagon(1, 2, 5, 5, 1)),
    ("sky", octagon(9, 2, 13, 5, 1)),
    ("white", [(2, 4), (3, 4), (2, 3)]),
    ("white", [(10, 4), (11, 4), (10, 3)]),
])

# Nested octagons make the stripes; ropes are a trapezoid with a sky triangle cut out.
level("67 Balloon", 11, 15, [
    ("sky", rect(0, 0, 10, 14)),
    ("red", octagon(0, 5, 10, 14, 3)),
    ("yellow", octagon(2, 5, 8, 14, 2)),
    ("red", rect(4, 5, 6, 14)),
    ("brown", [(2, 5), (8, 5), (6, 3), (4, 3)]),
    ("sky", [(3, 5), (7, 5), (5, 3)]),
    ("brown", rect(3, 0, 7, 2)),
])

# The front die hides part of the back die's third pip.
level("68 Dice", 15, 15, [
    ("green", rect(0, 0, 14, 14)),
    ("red", octagon(0, 4, 10, 14, 1)),
    ("white", diamond(2, 12, 1)),
    ("white", diamond(5, 9, 1)),
    ("white", diamond(8, 6, 1)),
    ("cream", octagon(8, 0, 14, 6, 1)),
    ("black", diamond(11, 3, 1)),
])

# The wavy hem is cut out of the body with two navy triangles.
level("69 Ghost", 11, 13, [
    ("navy", rect(0, 0, 10, 12)),
    ("white", [(1, 1), (9, 1), (9, 8), (7, 10), (3, 10), (1, 8)]),
    ("navy", [(2, 1), (4, 1), (3, 2)]),
    ("navy", [(6, 1), (8, 1), (7, 2)]),
    ("black", rect(3, 6, 4, 7)),
    ("black", rect(6, 6, 7, 7)),
    ("black", diamond(5, 4, 1)),
])

# Only the four tips of the orange diamond show around the yellow square painted over it.
level("70 Sunflower", 13, 15, [
    ("orange", diamond(6, 9, 5)),
    ("yellow", rect(3, 6, 9, 12)),
    ("brown", octagon(4, 7, 8, 11, 1)),
    ("lightbrown", diamond(6, 9, 1)),
    ("green", [(5, 0), (7, 0), (7, 3), (6, 4), (5, 3)]),
    ("green", [(7, 1), (10, 1), (10, 4)]),
    ("green", [(5, 2), (2, 2), (2, 5)]),
])

# Points are what is left after cutting two notches.
level("71 Crown", 13, 10, [
    ("yellow", rect(0, 1, 12, 9)),
    ("white", [(1, 9), (5, 9), (3, 7)]),
    ("white", [(7, 9), (11, 9), (9, 7)]),
    ("orange", rect(0, 1, 12, 3)),
    ("red", diamond(6, 5, 1)),
    ("blue", diamond(2, 2, 1)),
    ("blue", diamond(10, 2, 1)),
])

# Open flap painted over the door; crescent moon cut out of a full one.
# A shorter solution found by solve.py.
level("72 Tent", 15, 11, [
    ("navy", [(0, 0), (14, 0), (14, 10), (0, 10)]),
    ("yellow", [(6, 10), (11, 5), (13, 5), (14, 6), (14, 8), (12, 10)]),
    ("green", [(0, 0), (14, 0), (14, 2), (0, 2)]),
    ("navy", [(0, 6), (12, 6), (13, 7), (13, 10), (0, 10)]),
    ("orange", [(0, 2), (12, 2), (6, 8)]),
    ("brown", [(3, 2), (5, 2), (5, 4)]),
])

# The frosting covers the top of the striped wrapper, and cream is painted over the frosting.
level("73 Cupcake", 11, 13, [
    ("sky", rect(0, 0, 10, 12)),
    ("lightbrown", [(2, 0), (8, 0), (9, 1), (9, 5), (1, 5), (1, 1)]),
    ("sand", rect(3, 0, 4, 5)),
    ("sand", rect(6, 0, 7, 5)),
    ("pink", octagon(0, 4, 10, 9, 2)),
    ("white", [(2, 8), (8, 8), (6, 10), (4, 10)]),
    ("red", diamond(5, 10, 1)),
])

# The one-cell lime skin is the rim of two lime octagons after two cream ones are painted inside them.
level("74 Pear", 11, 15, [
    ("lime", octagon(0, 0, 10, 8, 3)),
    ("lime", octagon(2, 5, 8, 12, 2)),
    ("cream", octagon(1, 1, 9, 7, 2)),
    ("cream", octagon(3, 6, 7, 11, 1)),
    ("brown", [(5, 2), (6, 3), (6, 4), (5, 5), (4, 4), (4, 3)]),
    ("brown", [(5, 12), (6, 12), (7, 13), (7, 14), (6, 14), (5, 13)]),
    ("green", [(7, 12), (9, 12), (10, 13), (8, 13)]),
])

# The curved arms are a navy shape with a sky shape cut out, the shaft fills the gap.
level("75 Anchor", 13, 13, [
    ("sky", rect(0, 0, 12, 12)),
    ("navy", [(0, 6), (0, 4), (4, 0), (8, 0), (12, 4), (12, 6)]),
    ("sky", [(2, 6), (2, 5), (5, 2), (7, 2), (10, 5), (10, 6)]),
    ("navy", rect(5, 1, 7, 9)),
    ("navy", rect(2, 8, 10, 9)),
    ("navy", octagon(4, 9, 8, 12, 1)),
    ("sky", [(5, 11), (7, 11), (6, 10)]),
])

# Arches cut out of a stone block, then the river laid over the feet.
level("76 Bridge", 15, 11, [
    ("sky", rect(0, 0, 14, 10)),
    ("yellow", octagon(9, 5, 13, 9, 1)),
    ("grey", rect(0, 1, 14, 6)),
    ("sky", [(2, 1), (6, 1), (6, 3), (5, 4), (3, 4), (2, 3)]),
    ("sky", [(8, 1), (12, 1), (12, 3), (11, 4), (9, 4), (8, 3)]),
    ("blue", rect(0, 0, 14, 1)),
    ("darkgrey", rect(0, 6, 14, 7)),
])

# Hanging loop is a block with a hole that the bell closes; clapper hangs behind the rim.
level("77 Bell", 11, 14, [
    ("sky", rect(0, 0, 10, 13)),
    ("brown", rect(3, 10, 7, 13)),
    ("sky", [(4, 12), (6, 12), (5, 11)]),
    ("black", diamond(5, 2, 1)),
    ("yellow", [(2, 5), (8, 5), (8, 9), (6, 11), (4, 11), (2, 9)]),
    ("orange", [(0, 3), (10, 3), (10, 4), (9, 5), (1, 5), (0, 4)]),
    ("cream", rect(3, 6, 4, 8)),
])

# Handle is a frame with a white hole, half hidden by the body.
level("78 Teapot", 15, 11, [
    ("teal", rect(0, 2, 4, 7)),
    ("white", rect(1, 3, 3, 6)),
    ("teal", [(10, 2), (11, 2), (14, 5), (14, 7), (13, 7), (10, 4)]),
    ("teal", octagon(3, 0, 11, 7, 2)),
    ("pink", diamond(7, 4, 2)),
    ("red", rect(4, 7, 10, 8)),
    ("red", [(6, 9), (8, 9), (7, 10)]),
])

# The filament is a V left of an orange triangle with a yellow one inside.
level("79 Light Bulb", 11, 14, [
    ("navy", rect(0, 0, 10, 13)),
    ("yellow", [(3, 4), (7, 4), (10, 7), (10, 10), (7, 13), (3, 13), (0, 10), (0, 7)]),
    ("orange", [(3, 9), (7, 9), (5, 7)]),
    ("yellow", [(4, 9), (6, 9), (5, 8)]),
    ("grey", rect(3, 1, 7, 4)),
    ("darkgrey", [(4, 1), (6, 1), (5, 0)]),
    ("white", [(2, 9), (2, 11), (4, 11)]),
])

# The veins are what is left of a dark green leaf after six light green pieces.
level("80 Leaf", 11, 11, [
    ("brown", [(0, 0), (1, 0), (3, 2), (2, 2)]),
    ("darkgreen", [(2, 2), (7, 2), (10, 5), (10, 10), (5, 10), (2, 7)]),
    ("green", [(2, 3), (2, 4), (3, 4)]),
    ("green", [(2, 6), (2, 7), (6, 7), (5, 6)]),
    ("green", [(4, 9), (8, 9), (9, 10), (5, 10)]),
    ("green", [(3, 2), (4, 2), (4, 3)]),
    ("green", [(6, 2), (7, 2), (7, 6), (6, 5)]),
    ("green", [(9, 4), (9, 8), (10, 9), (10, 5)]),
])

# The wing is a one-cell V; the water covers the belly.
level("81 Duck", 14, 10, [
    ("sky", rect(0, 0, 13, 9)),
    ("yellow", [(2, 1), (10, 1), (12, 3), (12, 5), (0, 5), (0, 3)]),
    ("yellow", octagon(8, 5, 12, 9, 1)),
    ("orange", [(12, 6), (13, 7), (12, 8)]),
    ("orange", [(3, 5), (7, 5), (5, 3)]),
    ("yellow", [(4, 5), (6, 5), (5, 4)]),
    ("black", [(10, 7), (11, 7), (11, 8)]),
    ("blue", rect(0, 0, 13, 2)),
])

# Sails cross in front of the tower and roof.
level("82 Windmill", 13, 15, [
    ("sky", rect(0, 0, 12, 14)),
    ("green", rect(0, 0, 12, 1)),
    ("lightbrown", rect(4, 1, 8, 9)),
    ("red", [(2, 9), (10, 9), (6, 13)]),
    ("white", [(2, 6), (3, 5), (10, 12), (9, 13)]),
    ("white", [(2, 12), (10, 4), (11, 5), (3, 13)]),
    ("brown", rect(5, 1, 7, 3)),
    ("darkgrey", diamond(6, 9, 1)),
])

# Notches cut in the colors of the board squares.
level("83 Chess Rook", 13, 15, [
    ("sand", rect(0, 0, 12, 14)),
    ("brown", rect(0, 7, 6, 14)),
    ("brown", rect(7, 0, 12, 6)),
    ("black", rect(1, 0, 11, 2)),
    ("black", rect(3, 2, 9, 11)),
    ("black", rect(1, 11, 11, 14)),
    ("brown", rect(3, 13, 4, 14)),
    ("sand", rect(8, 13, 9, 14)),
])

# Each arm is a rounded block with a white block cut out of it, and the trunk covers both cuts.
# A shorter solution found by solve.py.
level("84 Cactus", 13, 15, [
    ("green", [(3, 6), (7, 2), (8, 2), (10, 4), (10, 5), (6, 9), (5, 9), (3, 7)]),
    ("green", [(10, 5), (11, 6), (11, 9), (10, 10)]),
    ("green", [(1, 7), (2, 6), (2, 11), (1, 10)]),
    ("green", [(4, 1), (5, 0), (7, 0), (8, 1), (8, 12), (6, 14), (4, 12)]),
    ("pink", [(5, 13), (6, 12), (7, 13), (6, 14)]),
    ("orange", [(2, 3), (5, 0), (7, 0), (10, 3), (10, 4), (2, 4)]),
    ("brown", [(2, 3), (10, 3), (10, 4), (2, 4)]),
])

# One wide leg rectangle cut by the sky; the shell then covers the tops of the legs and the neck.
level("85 Turtle", 15, 10, [
    ("sky", rect(0, 0, 14, 9)),
    ("green", rect(2, 1, 10, 3)),
    ("sky", rect(4, 1, 8, 3)),
    ("sand", rect(0, 0, 14, 1)),
    ("green", octagon(10, 4, 14, 8, 1)),
    ("darkgreen", [(1, 3), (11, 3), (11, 4), (8, 7), (4, 7), (1, 4)]),
    ("lime", [(3, 4), (9, 4), (7, 6), (5, 6)]),
    ("black", [(12, 6), (13, 6), (13, 7)]),
])

# Each grape is painted over the ones behind it, in three shades so that neighbours differ.
# A shorter solution found by solve.py.
level("86 Grapes", 13, 13, [
    ("brown", [(6, 0), (7, 0), (7, 11), (6, 12)]),
    ("plum", [(5, 1), (6, 1), (12, 7), (12, 8), (11, 9), (10, 9), (5, 4)]),
    ("purple", [(1, 7), (7, 1), (8, 1), (8, 4), (3, 9), (2, 9), (1, 8)]),
    ("green", [(7, 10), (10, 10), (12, 12), (9, 12)]),
    ("violet", [(5, 1), (6, 0), (7, 0), (8, 1), (8, 8), (7, 9), (6, 9), (5, 8)]),
    ("plum", [(3, 4), (4, 3), (5, 3), (6, 4), (6, 5), (5, 6), (4, 6), (3, 5)]),
    ("purple", [(7, 4), (8, 3), (9, 3), (10, 4), (10, 5), (9, 6), (8, 6), (7, 5)]),
])

# The zigzag shell edge: yellow triangles cut into the shell.
level("87 Chick", 11, 11, [
    ("sky", rect(0, 0, 10, 10)),
    ("yellow", octagon(2, 4, 8, 10, 2)),
    ("cream", octagon(1, 0, 9, 6, 2)),
    ("yellow", [(2, 6), (4, 6), (3, 5)]),
    ("yellow", [(6, 6), (8, 6), (7, 5)]),
    ("orange", [(4, 7), (6, 7), (5, 6)]),
    ("black", rect(3, 8, 4, 9)),
    ("black", rect(6, 8, 7, 9)),
])

# The fronds are a green canopy with three sky wedges cut out of it; the sand covers the foot of the
# trunk.
level("88 Palm Tree", 15, 14, [
    ("sky", rect(0, 0, 14, 13)),
    ("lightbrown", [(1, 1), (2, 1), (8, 7), (7, 7)]),
    ("green", [(0, 8), (5, 13), (9, 13), (14, 8)]),
    ("sky", [(2, 8), (6, 8), (4, 10)]),
    ("sky", [(8, 8), (12, 8), (10, 10)]),
    ("sky", [(6, 13), (8, 13), (7, 12)]),
    ("brown", diamond(7, 8, 1)),
    ("blue", rect(0, 0, 14, 1)),
    ("sand", [(0, 0), (8, 0), (6, 2), (0, 2)]),
])

# One-cell nostrils: a dark rectangle with a snout-colored diamond on top; the head covers the ears.
level("89 Pig", 13, 11, [
    ("green", rect(0, 0, 12, 10)),
    ("rose", [(0, 6), (4, 6), (0, 10)]),
    ("rose", [(8, 6), (12, 6), (12, 10)]),
    ("pink", octagon(1, 0, 11, 8, 2)),
    ("rose", octagon(4, 1, 8, 4, 1)),
    ("darkred", rect(5, 2, 7, 3)),
    ("rose", diamond(6, 3, 1)),
    ("black", rect(3, 5, 4, 6)),
    ("black", rect(8, 5, 9, 6)),
])

# Wheels painted first and half covered by the body; smoke behind the chimney.
level("90 Train", 15, 11, [
    ("sky", rect(0, 0, 14, 10)),
    ("grey", octagon(0, 7, 5, 10, 1)),
    ("black", octagon(0, 0, 3, 3, 1)),
    ("black", octagon(5, 0, 8, 3, 1)),
    ("black", octagon(10, 0, 13, 3, 1)),
    ("red", rect(0, 2, 14, 5)),
    ("red", rect(9, 5, 14, 9)),
    ("sky", rect(10, 6, 12, 7)),
    ("black", rect(2, 5, 3, 7)),
])

# Black bands across a red board, red squares put back where they cross.
level("91 Checkerboard", 15, 15, [
    ("red", rect(0, 0, 14, 14)),
    ("black", rect(0, 3, 14, 5)),
    ("black", rect(0, 9, 14, 11)),
    ("black", rect(3, 0, 5, 14)),
    ("black", rect(9, 0, 11, 14)),
    ("red", rect(3, 3, 5, 5)),
    ("red", rect(9, 3, 11, 5)),
    ("red", rect(3, 9, 5, 11)),
    ("red", rect(9, 9, 11, 11)),
])

# The antennae are a one-cell V; the shell is rings painted inside each other.
level("92 Snail", 15, 11, [
    ("sky", rect(0, 0, 14, 10)),
    ("sand", rect(0, 1, 13, 2)),
    ("sand", octagon(10, 1, 13, 7, 1)),
    ("lightbrown", [(10, 10), (14, 10), (12, 8)]),
    ("sky", [(11, 10), (13, 10), (12, 9)]),
    ("brown", octagon(1, 2, 10, 10, 3)),
    ("orange", octagon(3, 3, 9, 9, 2)),
    ("brown", octagon(4, 4, 8, 8, 1)),
    ("orange", rect(5, 5, 7, 6)),
])

# The tail fluke and the spout are one-cell Vs.
level("93 Whale", 15, 12, [
    ("sky", rect(0, 0, 14, 11)),
    ("blue", [(2, 4), (4, 2), (11, 2), (13, 4), (13, 6), (11, 8), (5, 8), (2, 5)]),
    ("blue", [(0, 9), (4, 9), (2, 7)]),
    ("sky", [(1, 9), (3, 9), (2, 8)]),
    ("blue", [(2, 7), (2, 5), (4, 5)]),
    ("white", [(8, 11), (12, 11), (10, 9)]),
    ("sky", [(9, 11), (11, 11), (10, 10)]),
    ("black", [(11, 5), (12, 5), (12, 6)]),
    ("navy", rect(0, 0, 14, 2)),
])

# The head covers the bottom of the ears.
level("94 Mouse", 13, 11, [
    ("sand", rect(0, 0, 12, 10)),
    ("grey", octagon(0, 5, 5, 10, 1)),
    ("grey", octagon(7, 5, 12, 10, 1)),
    ("pink", octagon(1, 6, 4, 9, 1)),
    ("pink", octagon(8, 6, 11, 9, 1)),
    ("grey", [(2, 7), (10, 7), (10, 5), (6, 1), (2, 5)]),
    ("black", rect(4, 5, 5, 6)),
    ("black", rect(7, 5, 8, 6)),
    ("pink", diamond(6, 1, 1)),
])

# The ears are a one-cell V, cut out with moon yellow since the moon is behind.
# A shorter solution found by solve.py.
level("95 Bat", 15, 11, [
    ("navy", [(0, 0), (14, 0), (14, 10), (0, 10)]),
    ("yellow", [(0, 6), (1, 5), (13, 5), (14, 6), (14, 8), (0, 8)]),
    ("black", [(0, 6), (2, 4), (4, 6), (4, 7), (2, 9), (0, 9)]),
    ("black", [(10, 6), (12, 4), (14, 6), (14, 9), (12, 9), (10, 7)]),
    ("black", [(2, 6), (7, 1), (12, 6)]),
    ("black", [(5, 8), (7, 6), (9, 8), (9, 9), (8, 10), (6, 10), (5, 9)]),
    ("yellow", [(5, 9), (7, 7), (9, 9), (8, 10), (6, 10)]),
])

# The head covers the bottom of the ears.
level("96 Rabbit", 11, 14, [
    ("green", rect(0, 0, 10, 13)),
    ("white", octagon(1, 6, 4, 13, 1)),
    ("white", octagon(6, 6, 9, 13, 1)),
    ("pink", rect(2, 8, 3, 12)),
    ("pink", rect(7, 8, 8, 12)),
    ("white", octagon(1, 0, 9, 8, 2)),
    ("black", rect(3, 4, 4, 5)),
    ("black", rect(6, 4, 7, 5)),
    ("pink", [(4, 3), (6, 3), (5, 2)]),
])

# The smile is a one-cell V: a dark triangle with a green one inside.
level("97 Frog", 13, 11, [
    ("sky", rect(0, 0, 12, 10)),
    ("green", octagon(1, 6, 5, 10, 1)),
    ("green", octagon(7, 6, 11, 10, 1)),
    ("green", octagon(0, 0, 12, 7, 3)),
    ("white", rect(2, 7, 4, 9)),
    ("white", rect(8, 7, 10, 9)),
    ("black", rect(3, 8, 4, 9)),
    ("black", rect(8, 8, 9, 9)),
    ("darkgreen", [(3, 4), (9, 4), (6, 1)]),
    ("green", [(4, 4), (8, 4), (6, 2)]),
])

# The hands are two legs of a black triangle with a cream triangle cut out; bells and legs go behind
# the case.
level("98 Alarm Clock", 13, 15, [
    ("darkgrey", diamond(2, 12, 2)),
    ("darkgrey", diamond(10, 12, 2)),
    ("darkgrey", [(1, 0), (3, 0), (3, 2)]),
    ("darkgrey", [(9, 0), (11, 0), (9, 2)]),
    ("red", octagon(0, 1, 12, 13, 4)),
    ("cream", octagon(1, 2, 11, 12, 3)),
    ("black", [(6, 7), (6, 11), (10, 7)]),
    ("cream", [(7, 8), (7, 10), (9, 8)]),
    ("black", [(5, 2), (7, 2), (6, 3)]),
    ("black", [(1, 6), (1, 8), (2, 7)]),
])

# Portholes are grey rings (sky diamonds inside grey ones); propeller behind the hull.
level("99 Submarine", 15, 12, [
    ("blue", rect(0, 0, 14, 11)),
    ("darkgrey", [(0, 2), (2, 4), (0, 6)]),
    ("yellow", octagon(1, 1, 14, 6, 2)),
    ("yellow", rect(5, 6, 9, 8)),
    ("yellow", rect(7, 8, 8, 11)),
    ("yellow", rect(7, 10, 10, 11)),
    ("grey", diamond(5, 4, 2)),
    ("sky", diamond(5, 4, 1)),
    ("grey", diamond(10, 4, 2)),
    ("sky", diamond(10, 4, 1)),
])

# The legs are a one-cell trapezoid outline behind the body; notches make the pincers.
# A shorter solution found by solve.py.
level("100 Crab", 15, 11, [
    ("sand", [(0, 0), (14, 0), (14, 10), (0, 10)]),
    ("red", [(0, 0), (14, 0), (7, 7)]),
    ("red", [(9, 5), (13, 5), (14, 6), (14, 10)]),
    ("red", [(0, 6), (1, 5), (2, 5), (3, 6), (3, 7), (0, 10)]),
    ("sand", [(1, 0), (13, 0), (7, 6)]),
    ("red", [(3, 3), (5, 1), (9, 1), (11, 3), (11, 9), (10, 10), (4, 10), (3, 9)]),
    ("sand", [(5, 7), (9, 7), (9, 10), (5, 10)]),
    ("black", [(8, 4), (9, 4), (9, 5), (8, 5)]),
    ("black", [(5, 4), (6, 4), (6, 5), (5, 5)]),
])

def main(arguments):
    force = "--force" in arguments
    arguments = [argument for argument in arguments if argument != "--force"]
    if not arguments or arguments[0] not in ("preview", "write"):
        sys.exit(__doc__)

    names = arguments[1:] or list(LEVELS)
    unknown = [name for name in names if name not in LEVELS]
    if unknown:
        sys.exit(f"Unknown levels: {', '.join(unknown)}")

    for name in names:
        if arguments[0] == "preview":
            preview(name)
            print()
            continue

        path = os.path.join(LEVELS_FOLDER, name + ".json")
        if os.path.exists(path) and not force:
            print("skipped", name, "(exists, use --force to replace)")
            continue
        with open(path, "w") as file:
            file.write(to_json(name))
        print("wrote", name)


if __name__ == "__main__":
    main(sys.argv[1:])
