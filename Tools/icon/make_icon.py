"""Draws the app icon and the splash screen logo as PNG files.

The picture is a grid being painted in a diagonal sweep in the colors of the
title, like the painting on the main menu, with the last cells still white and
showing their target color as a border, like an unfinished level.

    python3 Tools/icon/make_icon.py

Writes to Assets/Sprites/App/, where the Player Settings already use them, so
running it again is enough to change the icon. Also draws the graphics of the
Google Play listing into docs/store/, outside Assets/ so they are not built
into the game. Needs no packages.
"""

import os
import struct
import zlib

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Sprites", "App")
STORE_OUT = os.path.join(os.path.dirname(__file__), "..", "..", "docs", "store")

# MainMenu.TITLE_COLORS, and the background color of the splash screen.
TITLE_COLORS = [
    (0.90, 0.22, 0.21), (0.98, 0.55, 0.00), (0.99, 0.85, 0.21),
    (0.30, 0.69, 0.31), (0.12, 0.53, 0.90), (0.56, 0.14, 0.67),
]
TITLE_COLORS = [tuple(round(c * 255) for c in color) for color in TITLE_COLORS]
BACKGROUND = (35, 31, 32)
WHITE = (255, 255, 255)

CELLS = 6
# Cells on or above this diagonal (x + y, from the bottom left) are unpainted.
UNPAINTED = 9
GAP = 0.08     # between cells, as a part of a cell
BORDER = 0.16  # of an unpainted cell, as a part of a cell


def write_png(path, pixels, alpha=True):
    """Writes rows of (r, g, b, a) tuples, the top row first. Without alpha the
    file has no transparency, as Google Play requires of the feature graphic."""
    height, width = len(pixels), len(pixels[0])
    channels = 4 if alpha else 3
    raw = b"".join(b"\0" + bytes(value for pixel in row for value in pixel[:channels]) for row in pixels)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n")
        file.write(chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6 if alpha else 2, 0, 0, 0)))
        file.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        file.write(chunk(b"IEND", b""))


def canvas(width, height, color=None):
    fill = (*color, 255) if color else (0, 0, 0, 0)
    return [[fill] * width for _ in range(height)]


def rect(pixels, left, top, width, height, color):
    fill(pixels, left, top, width, height, (*color, 255))


def fill(pixels, left, top, width, height, pixel):
    for y in range(max(0, round(top)), min(len(pixels), round(top + height))):
        row = pixels[y]
        for x in range(max(0, round(left)), min(len(row), round(left + width))):
            row[x] = pixel


def cell_color(x, y):
    """The target color of a cell, counted from the bottom left."""
    return TITLE_COLORS[(x + y) * len(TITLE_COLORS) // (2 * CELLS - 1)]


def grid(pixels, left, top, size, single_color=None):
    """Draws the grid in a square of the given size, in its own colors or in
    one color, with the unpainted cells as transparent squares."""
    cell = size / CELLS
    gap = cell * GAP
    for y in range(CELLS):
        for x in range(CELLS):
            color = single_color or cell_color(x, y)
            cell_left = left + x * cell + gap / 2
            cell_top = top + (CELLS - 1 - y) * cell + gap / 2
            inner = cell - gap
            if x + y < UNPAINTED:
                rect(pixels, cell_left, cell_top, inner, inner, color)
            else:
                border = cell * BORDER
                rect(pixels, cell_left, cell_top, inner, inner, color)
                hole = (0, 0, 0, 0) if single_color else (*WHITE, 255)
                fill(pixels, cell_left + border, cell_top + border, inner - 2 * border, inner - 2 * border, hole)


# 5 by 7 letters, for the logo.
FONT = {
    "P": ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
    "I": ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####"],
    "X": ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"],
    "E": ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
    "L": ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
    "A": [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    "N": ["#...#", "##..#", "#.#.#", "#.#.#", "#..##", "#...#", "#...#"],
    "T": ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
    "R": ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
    "C": [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
    "H": ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    "G": [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###."],
}


def text_width(text, scale):
    return (len(text) * 6 - 1) * scale


def text(pixels, line, center, top, scale, first_color):
    """Draws a line of text, each letter in the next title color, as MainMenu.Colorize does."""
    x = center - text_width(line, scale) / 2
    index = first_color
    for letter in line:
        if letter != " ":
            color = TITLE_COLORS[index % len(TITLE_COLORS)]
            index += 1
            for row, bits in enumerate(FONT[letter]):
                for column, bit in enumerate(bits):
                    if bit == "#":
                        rect(pixels, x + column * scale, top + row * scale, scale, scale, color)
        x += 6 * scale
    return index


def main():
    os.makedirs(OUT, exist_ok=True)

    # The icon for every platform but Android: the grid on the background.
    size = 1024
    icon = canvas(size, size, BACKGROUND)
    grid(icon, size * 0.14, size * 0.14, size * 0.72)
    write_png(os.path.join(OUT, "Icon.png"), icon)

    # The adaptive icon of Android 8 and later, the only kind Unity sets for
    # Android. The launcher masks it to its
    # own shape and only the middle 66 of 108 units are certain to be shown,
    # so the grid stays well within that.
    size = 432
    write_png(os.path.join(OUT, "Icon Background.png"), canvas(size, size, BACKGROUND))
    foreground = canvas(size, size)
    grid(foreground, size * 0.27, size * 0.27, size * 0.46)
    write_png(os.path.join(OUT, "Icon Foreground.png"), foreground)

    # The monochrome layer, which Android 13 and later tint for themed icons.
    monochrome = canvas(size, size)
    grid(monochrome, size * 0.27, size * 0.27, size * 0.46, WHITE)
    write_png(os.path.join(OUT, "Icon Monochrome.png"), monochrome)

    # The splash screen logo: the grid above the name, on a transparent
    # background, as the splash screen has the background color.
    scale = 12
    lines = ["PIXEL PAINTER", "CHALLENGE"]
    width = text_width(lines[0], scale)
    grid_size = 360
    line_gap = 4 * scale
    height = grid_size + 2 * line_gap + len(lines) * 7 * scale + (len(lines) - 1) * 3 * scale
    logo = canvas(width, height)
    grid(logo, (width - grid_size) / 2, 0, grid_size)
    top = grid_size + 2 * line_gap
    color = 0
    for line in lines:
        color = text(logo, line, width / 2, top, scale, color)
        top += 10 * scale
    write_png(os.path.join(OUT, "Splash Logo.png"), logo)

    store_graphics()


def store_graphics():
    """The icon and feature graphic of the Google Play listing."""
    os.makedirs(STORE_OUT, exist_ok=True)

    # 512 by 512, full square: Google Play rounds the corners itself.
    size = 512
    icon = canvas(size, size, BACKGROUND)
    grid(icon, size * 0.14, size * 0.14, size * 0.72)
    write_png(os.path.join(STORE_OUT, "Icon 512.png"), icon)

    # 1024 by 500 without transparency: the grid on the left and the name on
    # the right, away from the edges, which Google Play may crop.
    width, height = 1024, 500
    feature = canvas(width, height, BACKGROUND)
    grid_size = 340
    grid(feature, 90, (height - grid_size) / 2, grid_size)
    scale = 6
    lines = ["PIXEL PAINTER", "CHALLENGE"]
    text_height = len(lines) * 7 * scale + (len(lines) - 1) * 4 * scale
    top = (height - text_height) / 2
    color = 0
    for line in lines:
        color = text(feature, line, 730, top, scale, color)
        top += 11 * scale
    write_png(os.path.join(STORE_OUT, "Feature Graphic.png"), feature, alpha=False)


if __name__ == "__main__":
    main()
