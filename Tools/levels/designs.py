#!/usr/bin/env python3
"""Pixel art levels designed as strokes: painting the strokes in order makes the
picture, and they are also the recorded solution of the level.

    python3 Tools/levels/designs.py preview [level...]
    python3 Tools/levels/designs.py write [level...] [--force]

preview prints the pictures as letters, with . for white. write saves them in
Assets/Resources/Levels, but skips levels that already exist unless --force is
given, as that would undo changes made in the Levels window (star limits,
tutorial). The star limits are the number of strokes, +1 and +3.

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
    "cream": (255, 248, 225),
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

    return ("{\n" + f"\t\"width\": {w},\n\t\"height\": {h},\n\t\"stars\": [{n}, {n + 1}, {n + 3}],\n"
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

level("11 Tulip", 11, 13, [
    ("green", rect(5, 0, 6, 7)),
    ("green", [(5, 1), (5, 4), (2, 1)]),
    ("green", [(6, 2), (9, 5), (6, 5)]),
    ("red", [(4, 7), (7, 7), (8, 8), (8, 11), (3, 11), (3, 8)]),
    ("red", [(3, 11), (4, 11), (3, 12)]),
    ("red", rect(5, 11, 6, 12)),
    ("red", [(7, 11), (8, 11), (8, 12)]),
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

level("17 Mug", 12, 10, [
    ("blue", rect(9, 2, 11, 6)),
    ("white", [(8, 3), (9, 4), (8, 5)]),
    ("blue", rect(1, 0, 8, 7)),
    ("brown", rect(2, 6, 7, 7)),
    ("grey", [(3, 8), (4, 8), (5, 9), (4, 9)]),
    ("grey", [(5, 8), (6, 8), (7, 9), (6, 9)]),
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

level("20 Butterfly", 15, 11, [
    ("purple", [(0, 3), (3, 0), (6, 3), (6, 7), (3, 10), (0, 10)]),
    ("purple", [(8, 3), (11, 0), (14, 3), (14, 10), (11, 10), (8, 7)]),
    ("pink", [(1, 7), (3, 9), (5, 7), (3, 5)]),
    ("pink", [(9, 7), (11, 9), (13, 7), (11, 5)]),
    ("black", rect(6, 1, 8, 8)),
    ("black", [(6, 8), (8, 8), (7, 9)]),
])

level("21 Mountain", 15, 11, [
    ("sky", rect(0, 0, 14, 10)),
    ("darkgrey", [(5, 1), (14, 1), (14, 2), (10, 6)]),
    ("grey", [(0, 1), (12, 1), (6, 7)]),
    ("white", [(4, 5), (8, 5), (6, 7)]),
    ("green", rect(0, 0, 14, 1)),
    ("yellow", octagon(1, 7, 4, 10, 1)),
])

level("22 Cat", 13, 12, [
    ("orange", [(1, 7), (5, 7), (1, 11)]),
    ("orange", [(7, 7), (11, 7), (11, 11)]),
    ("orange", octagon(1, 0, 11, 8, 2)),
    ("green", rect(3, 4, 4, 5)),
    ("green", rect(8, 4, 9, 5)),
    ("pink", [(5, 3), (7, 3), (6, 2)]),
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

level("29 Snowman", 11, 15, [
    ("sky", rect(0, 1, 10, 14)),
    ("white", octagon(1, 1, 9, 7, 2)),
    ("white", octagon(2, 6, 8, 11, 1)),
    ("black", rect(2, 11, 8, 12)),
    ("black", rect(3, 12, 7, 14)),
    ("black", rect(3, 9, 4, 10)),
    ("black", rect(6, 9, 7, 10)),
    ("orange", [(4, 8), (6, 8), (5, 7)]),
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
