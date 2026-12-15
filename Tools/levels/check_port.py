#!/usr/bin/env python3
"""Checks that outline.py still matches the game: replays the solution of every
level file and compares the result with its picture.

    python3 Tools/levels/check_port.py
"""
import glob
import json
import os
import sys

from designs import LEVELS_FOLDER
from outline import check_stroke, shape


def is_white(color):
    return color["r"] == color["g"] == color["b"] == 1.0


def check(path):
    data = json.load(open(path))
    width, height, colors = data["width"], data["height"], data["colors"]

    # None is a cell that was not painted, which is white.
    painted = {(x, y): None for x in range(width) for y in range(height)}
    for stroke in data["solution"]:
        corners = [(corner["x"], corner["y"]) for corner in stroke["corners"]]
        check_stroke(corners, width, height, os.path.basename(path))
        for cell in shape(corners, width, height):
            painted[cell] = stroke["color"]

    wrong = []
    for index, target in enumerate(data["grid"]):
        cell = (index % width, index // width)
        color = painted[cell]
        if color != target and not (color is None and is_white(colors[target])):
            wrong.append(cell)
    return wrong


def main():
    failed = False
    for path in sorted(glob.glob(os.path.join(LEVELS_FOLDER, "*.json"))):
        wrong = check(path)
        failed = failed or bool(wrong)
        print(os.path.basename(path), "OK" if not wrong else f"differs at {wrong[:5]}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
