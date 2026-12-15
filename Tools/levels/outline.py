"""A port of Assets/Rules/Outline.cs, to design levels outside Unity.

Keep it in step with the C# code: check_port.py replays every level file with it,
and the Unity tests replay every solution with the real rules.
"""

def sign(v):
    return (v > 0) - (v < 0)

def orientation(s, m, e):
    return sign((m[1] - s[1]) * (e[0] - m[0]) - (m[0] - s[0]) * (e[1] - m[1]))

def on_segment(s, e, p):
    return min(s[0], e[0]) <= p[0] <= max(s[0], e[0]) and min(s[1], e[1]) <= p[1] <= max(s[1], e[1])

def valid_line(a, b):
    dx, dy = a[0] - b[0], a[1] - b[1]
    if dx == 0 and dy == 0:
        return False
    return dx == 0 or dy == 0 or abs(dx) == abs(dy)

def crosses(corners, start, end):
    start_index = 1 if len(corners) > 2 and end == corners[0] else 0
    for i in range(start_index, len(corners) - 1):
        ls, le = corners[i], corners[i + 1]
        o1, o2 = orientation(start, end, ls), orientation(start, end, le)
        o3, o4 = orientation(ls, le, start), orientation(ls, le, end)
        if start == le:
            if o1 != 0:
                return False
            return (sign(end[0] - start[0]) != sign(le[0] - ls[0])) or (sign(end[1] - start[1]) != sign(le[1] - ls[1]))
        if o1 != o2 and o3 != o4:
            return True
        if o1 == 0 and on_segment(start, end, ls): return True
        if o2 == 0 and on_segment(start, end, le): return True
        if o3 == 0 and on_segment(ls, le, start): return True
        if o4 == 0 and on_segment(ls, le, end): return True
    return False

def is_convex(points):
    """Every corner on the same side of every line, or on it (see Outline.IsConvex)."""
    side = 0
    for i in range(len(points)):
        start, end = points[i], points[(i + 1) % len(points)]
        for point in points:
            point_side = sign((end[0] - start[0]) * (point[1] - start[1]) - (end[1] - start[1]) * (point[0] - start[0]))
            if point_side == 0:
                continue
            if side != 0 and point_side != side:
                return False
            side = point_side
    return True

def problem(corners, cell, w, h):
    if not (0 <= cell[0] < w and 0 <= cell[1] < h):
        return "outside"
    if not corners:
        return None
    if len(corners) == 2 and cell == corners[0]:
        return "too few"
    if not valid_line(corners[-1], cell):
        return "angle"
    if crosses(corners, corners[-1], cell):
        return "crossing"
    closes = len(corners) > 2 and cell == corners[0]
    return None if is_convex(corners if closes else corners + [cell]) else "concave"

def line(a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    steps = max(abs(dx), abs(dy))
    return [(a[0] + s * (dx // steps), a[1] + s * (dy // steps)) for s in range(1, steps + 1)]

def vertical_direction(corners, index, step, x):
    y = corners[index][1]
    while True:
        index = (index + step) % len(corners)
        if corners[index][1] != y:
            return sign(corners[index][1] - y), x
        x = max(x, corners[index][0])

def shape(corners, w, h):
    edge = set()
    for i in range(len(corners)):
        edge.update(line(corners[i], corners[(i + 1) % len(corners)]))
    cells = set(edge)
    for y in range(h):
        inside = False
        x = 0
        while x < w:
            c = (x, y)
            if c in edge:
                if c not in corners:
                    inside = not inside
                else:
                    i = corners.index(c)
                    prev, x = vertical_direction(corners, i, -1, x)
                    nxt, x = vertical_direction(corners, i, 1, x)
                    if -prev == nxt:
                        inside = not inside
            elif inside:
                cells.add(c)
            x += 1
    return cells

def check_stroke(corners, w, h, name):
    placed = []
    for c in corners:
        p = problem(placed, c, w, h)
        if p or c in placed:
            raise SystemExit(f"{name}: corner {c} after {placed}: {p or 'repeated'}")
        placed.append(c)
    p = problem(placed, placed[0], w, h)
    if len(placed) < 3 or p:
        raise SystemExit(f"{name}: can not close {placed}: {p}")

# Shapes, as lists of corners.

def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]

def diamond(cx, cy, r):
    return [(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)]

def octagon(x0, y0, x1, y1, c):
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]
