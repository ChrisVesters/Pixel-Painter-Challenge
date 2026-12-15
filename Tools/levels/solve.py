#!/usr/bin/env python3
"""Searches for solutions with fewer strokes than the recorded ones.

    python3 Tools/levels/solve.py [level...] [--beam N] [--seed N]

The recorded solution of a level sets its 3-star limit, so a shorter solution
makes the level easier than intended. For each level file this prints the
strokes of the recorded solution and of the shortest solution found, and for a
shorter one its strokes as corners. It exits with 1 if any level has a shorter
solution.

The search works backwards from the picture. The last stroke must be one convex
area of a single color in the picture. Once it is chosen, the cells it covers
can be anything for the strokes before it, so the next stroke back can cover
them too. A stroke is therefore best as large as possible, which keeps the
choices few. It is a beam search: at each step it keeps the most promising
states, so it can miss a solution, and finding none proves nothing. A stroke
is an area within 8 bounds: on x, y, x + y and x - y, which is what a convex
outline of straight and 45 degree lines covers.
"""
import glob
import json
import os
import random
import sys

from designs import C, LEVELS_FOLDER
from outline import problem, shape

DEFAULT_BEAM = 40
SEEDS_PER_COLOR = 24
TRIES_PER_SEED = 2
CANDIDATES_PER_STATE = 60
CANDIDATES_PER_COLOR = 6

# Moving a bound outwards: the 4 diagonal bounds alone, or a side with any of
# the 2 diagonal bounds at its corners, such that the cut corners keep their size.
# The bounds are x >= a, x <= b, y >= c, y <= d, x + y >= e, x + y <= f, x - y >= g, x - y <= h.
A, B, CC, D, E, F, G, H = range(8)
OUT = [-1, 1, -1, 1, -1, 1, -1, 1]
SIDES = {A: (E, G), B: (F, H), CC: (E, H), D: (F, G)}
# Two diagonal bounds at once: from a single cell, one alone adds nothing.
DIAGONAL_PAIRS = [(E, G), (E, H), (F, G), (F, H)]
MOVES = [(E,), (F,), (G,), (H,)] + DIAGONAL_PAIRS
for side, (first, second) in SIDES.items():
    MOVES += [(side,), (side, first), (side, second), (side, first, second)]
# Growing only these makes rectangles and diamonds, which free growth can miss
# when it stops halfway between them.
RECTANGLE_MOVES = [(side, first, second) for side, (first, second) in SIDES.items()]
DIAMOND_MOVES = [(E,), (F,), (G,), (H,)] + DIAGONAL_PAIRS


class Level:
    def __init__(self, path):
        data = json.load(open(path))
        self.name = os.path.basename(path)[:-5]
        self.w, self.h = data["width"], data["height"]
        self.colors = data["colors"]
        self.grid = data["grid"]
        self.recorded = len(data["solution"])
        self.cells = [(i % self.w, i // self.w) for i in range(self.w * self.h)]

        white = [c["r"] == c["g"] == c["b"] == 1.0 for c in self.colors]
        self.by_color = [self.mask(i for i, v in enumerate(self.grid) if v == color) for color in range(len(self.colors))]
        # The cells that must be painted: the rest is white from the start.
        self.need = self.mask(i for i, v in enumerate(self.grid) if not white[v])

        # Masks per bound, to find the cells within 8 bounds with 8 ANDs.
        w, h = self.w, self.h
        self.limits = [(0, w - 1), (0, w - 1), (0, h - 1), (0, h - 1), (0, w + h - 2), (0, w + h - 2), (-(h - 1), w - 1), (-(h - 1), w - 1)]
        values = [lambda x, y: x, lambda x, y: x, lambda x, y: y, lambda x, y: y,
                  lambda x, y: x + y, lambda x, y: x + y, lambda x, y: x - y, lambda x, y: x - y]
        self.bound_masks = []
        for bound in range(8):
            low, high = self.limits[bound]
            at_least = bound % 2 == 0
            self.bound_masks.append({
                limit: self.mask(i for i, (x, y) in enumerate(self.cells)
                                 if (values[bound](x, y) >= limit if at_least else values[bound](x, y) <= limit))
                for limit in range(low, high + 1)})

    def colors_left(self, covered):
        return sum(1 for cells in self.by_color if cells & self.need & ~covered)

    # An estimate of the strokes still needed: 1 for a color whose cells left
    # fit in one convex area of cells that it may paint, and 2 otherwise. Later
    # strokes back can cover more cells, so it is not a lower bound.
    def estimate(self, covered):
        total = 0
        for cells in self.by_color:
            left = cells & self.need & ~covered
            if not left:
                continue
            points = [self.cells[i] for i in range(self.w * self.h) if left >> i & 1]
            values = [[x for x, y in points], [y for x, y in points], [x + y for x, y in points], [x - y for x, y in points]]
            bounds = [f(v) for v in values for f in (min, max)]
            total += 1 if self.area(bounds) & ~(cells | covered) == 0 else 2
        return total

    def mask(self, indices):
        result = 0
        for i in indices:
            result |= 1 << i
        return result

    def area(self, bounds):
        result = -1
        for bound, limit in enumerate(bounds):
            result &= self.bound_masks[bound][limit]
        return result

    # The largest area around a cell within the allowed cells, grown one bound
    # at a time, picking among the moves that add the most cells.
    def grow(self, index, allowed, rng, moves=MOVES):
        x, y = self.cells[index]
        bounds = [x, x, y, y, x + y, x + y, x - y, x - y]
        if moves is DIAMOND_MOVES:
            bounds[:4] = [self.limits[A][0], self.limits[B][1], self.limits[CC][0], self.limits[D][1]]
        current = 1 << index
        while True:
            best, options = 0, []
            for move in moves:
                moved = list(bounds)
                for bound in move:
                    low, high = self.limits[bound]
                    moved[bound] = min(high, max(low, moved[bound] + OUT[bound]))
                if moved == bounds:
                    continue
                area = self.area(moved)
                if area & ~allowed or area == current:
                    continue
                gain = bin(area).count("1")
                if gain > best:
                    best, options = gain, [(moved, area)]
                elif gain == best:
                    options.append((moved, area))
            if not options:
                return current
            bounds, current = rng.choice(options)

    # The corners of an area, if it can be drawn as one outline.
    def corners(self, area):
        points = sorted(self.cells[i] for i in range(self.w * self.h) if area >> i & 1)
        hull = convex_hull(points)
        if len(hull) < 3:
            return None
        for start, end in zip(hull, hull[1:] + hull[:1]):
            dx, dy = end[0] - start[0], end[1] - start[1]
            if dx and dy and abs(dx) != abs(dy):
                return None
        for i in range(1, len(hull) + 1):
            if problem(hull[:i], hull[i % len(hull)], self.w, self.h):
                return None
        if set(shape(hull, self.w, self.h)) != set(points):
            return None
        return hull


def convex_hull(points):
    """The corners of the convex hull, counterclockwise, without corners on a straight line."""
    def cross(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])

    if len(points) < 3:
        return points
    lower, upper = [], []
    for p in points:
        while len(lower) >= 2 and cross(lower[-2], lower[-1], p) <= 0:
            lower.pop()
        lower.append(p)
    for p in reversed(points):
        while len(upper) >= 2 and cross(upper[-2], upper[-1], p) <= 0:
            upper.pop()
        upper.append(p)
    return lower[:-1] + upper[:-1]


def solve(level, beam, rng, max_strokes):
    """The shortest solution found with at most max_strokes strokes, as (color, corners) in painting order."""
    # A state is the cells covered by the strokes chosen so far (the last
    # strokes of the solution), with those strokes.
    states = [(0, [])]
    seen = {0}
    drawable = {}
    for depth in range(max_strokes):
        children = []
        for covered, strokes in states:
            for area, color in candidates(level, covered, rng):
                key = (area, color)
                if key not in drawable:
                    drawable[key] = level.corners(area)
                if drawable[key] is None:
                    continue
                child = covered | area
                if child in seen:
                    continue
                seen.add(child)
                child_strokes = [(color, drawable[key])] + strokes
                if level.need & ~child == 0:
                    return child_strokes
                # Every color with cells left to paint needs a stroke more.
                if depth + 1 + level.colors_left(child) <= max_strokes:
                    children.append((child, child_strokes))

        # The states with the fewest strokes left by the estimate, then the fewest
        # cells left to paint, and then the most cells covered, taken in turn by the color of their latest stroke: a stroke
        # that paints nothing new, like a white eye, can be what makes the
        # strokes before it possible.
        children.sort(key=lambda state: (level.estimate(state[0]), bin(level.need & ~state[0]).count("1"),
                                         -bin(state[0]).count("1")))
        by_color = {}
        for state in children:
            by_color.setdefault(state[1][0][0], []).append(state)
        states = []
        for rank in range(beam):
            states += [group[rank] for group in by_color.values() if rank < len(group)]
        states = states[:beam]
        if not states:
            return None
    return None


def candidates(level, covered, rng):
    found = {}
    for color, cells in enumerate(level.by_color):
        new = cells & ~covered
        if not new:
            continue
        allowed = cells | covered
        seeds = [i for i in range(level.w * level.h) if new >> i & 1]
        for index in rng.sample(seeds, min(len(seeds), SEEDS_PER_COLOR)):
            for moves in [MOVES] * TRIES_PER_SEED + [RECTANGLE_MOVES, DIAMOND_MOVES]:
                area = level.grow(index, allowed, rng, moves)
                if bin(area).count("1") >= 3:
                    found[(area, color)] = (bin(level.need & area & ~covered).count("1"), bin(area & ~covered).count("1"))
    # The strokes that paint the most cells that still need it, and then the
    # most new cells. The best few of every color are kept, as a stroke that
    # only covers white cells can be what makes an earlier stroke possible.
    ranked = sorted(found, key=lambda key: (-found[key][0], -found[key][1]))
    kept = ranked[:CANDIDATES_PER_STATE]
    for color in range(len(level.by_color)):
        kept += [key for key in ranked if key[1] == color][:CANDIDATES_PER_COLOR]
    return list(dict.fromkeys(kept))


def check(level, strokes):
    """Paints the strokes and compares the result with the picture."""
    painted = {}
    for color, corners in strokes:
        for cell in shape(corners, level.w, level.h):
            painted[cell] = color
    for i, (x, y) in enumerate(level.cells):
        color = painted.get((x, y))
        if color is None:
            if level.need >> i & 1:
                return False
        elif color != level.grid[i]:
            return False
    return True


def color_name(level, index):
    c = level.colors[index]
    rgb = tuple(round(c[k] * 255) for k in "rgb")
    return next((name for name, value in C.items() if value == rgb), f"color {index}")


def main(arguments):
    beam = DEFAULT_BEAM
    seed = 1
    names = []
    while arguments:
        argument = arguments.pop(0)
        if argument == "--beam":
            beam = int(arguments.pop(0))
        elif argument == "--seed":
            seed = int(arguments.pop(0))
        else:
            names.append(argument)

    paths = sorted(glob.glob(os.path.join(LEVELS_FOLDER, "*.json")))
    if names:
        paths = [path for path in paths if os.path.basename(path)[:-5] in names]

    shorter = False
    for path in paths:
        level = Level(path)
        rng = random.Random(seed)
        strokes = solve(level, beam, rng, level.recorded)
        if strokes and not check(level, strokes):
            sys.exit(f"{level.name}: the solver found a wrong solution")
        found = len(strokes) if strokes else None
        print(f"{level.name:18} recorded {level.recorded:2}  found {found if found else '-'}", flush=True)
        if found and found < level.recorded:
            shorter = True
            for color, corners in strokes:
                print(f"    (\"{color_name(level, color)}\", {corners}),")
    sys.exit(1 if shorter else 0)


if __name__ == "__main__":
    main(sys.argv[1:])
