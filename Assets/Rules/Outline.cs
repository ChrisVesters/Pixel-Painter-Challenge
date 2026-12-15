using System;
using System.Collections.Generic;

using UnityEngine;

public enum LineProblem
{
	None,
	OutsideGrid,
	WrongAngle,
	Crossing,
	TooFewCorners,
	Concave
}

// The shape the player is drawing: a list of corners, connected by lines that
// are horizontal, vertical or at 45 degrees, and that do not cross each other.
// The shape must be convex: it can not have corners that point inwards, so an
// L, a staircase or a plus takes several strokes.
public class Outline
{
	private readonly RectInt bounds;
	private readonly bool convexOnly;
	private readonly List<Vector2Int> corners = new();

	// Shapes that are not convex are only allowed to test the fill.
	public Outline(RectInt bounds, bool convexOnly = true)
	{
		this.bounds = bounds;
		this.convexOnly = convexOnly;
	}

	public IReadOnlyList<Vector2Int> Corners => corners;
	public bool IsEmpty => corners.Count == 0;
	public Vector2Int First => corners[0];
	public Vector2Int Last => corners[corners.Count - 1];

	// Whether the cell can be the next corner. This includes the first corner,
	// if a line to it would close the outline.
	public bool CanAdd(Vector2Int cell)
	{
		return GetProblem(cell) == LineProblem.None;
	}

	// Why the cell can not be the next corner.
	public LineProblem GetProblem(Vector2Int cell)
	{
		if (!bounds.Contains(cell))
		{
			return LineProblem.OutsideGrid;
		}

		if (IsEmpty)
		{
			return LineProblem.None;
		}

		if (corners.Count == 2 && cell == First)
		{
			return LineProblem.TooFewCorners;
		}

		if (!IsValidLine(Last, cell))
		{
			return LineProblem.WrongAngle;
		}

		if (CrossesOtherLines(Last, cell))
		{
			return LineProblem.Crossing;
		}

		bool closes = corners.Count > 2 && cell == First;
		return convexOnly && !IsConvex(closes ? corners : new List<Vector2Int>(corners) { cell })
			? LineProblem.Concave
			: LineProblem.None;
	}

	// Whether the corners, closed by a line from the last to the first, make a
	// convex shape: then every corner is on the same side of every line, or on
	// it. Every part of a convex shape, closed in the same way, is convex too, so
	// this also works while the outline is being drawn.
	private static bool IsConvex(List<Vector2Int> points)
	{
		int side = 0;
		for (int index = 0; index < points.Count; ++index)
		{
			Vector2Int start = points[index];
			Vector2Int end = points[(index + 1) % points.Count];
			foreach (Vector2Int point in points)
			{
				int pointSide = Math.Sign((end.x - start.x) * (point.y - start.y) - (end.y - start.y) * (point.x - start.x));
				if (pointSide == 0)
				{
					continue;
				}
				if (side != 0 && pointSide != side)
				{
					return false;
				}
				side = pointSide;
			}
		}
		return true;
	}

	public bool IsClosedBy(Vector2Int cell)
	{
		return corners.Count > 2 && cell == First && CanAdd(cell);
	}

	public void Add(Vector2Int cell)
	{
		if (!CanAdd(cell) || corners.Contains(cell))
		{
			throw new ArgumentException($"{cell} is not a valid next corner");
		}

		corners.Add(cell);
	}

	public void AddRange(IEnumerable<Vector2Int> cells)
	{
		foreach (Vector2Int cell in cells)
		{
			Add(cell);
		}
	}

	public void RemoveLast()
	{
		corners.RemoveAt(corners.Count - 1);
	}

	public void Clear()
	{
		corners.Clear();
	}

	// All cells on or inside the closed outline.
	public HashSet<Vector2Int> GetShape()
	{
		if (corners.Count == 0 || !IsClosedBy(First))
		{
			throw new InvalidOperationException("The outline can not be closed");
		}

		HashSet<Vector2Int> edge = GetEdge();
		HashSet<Vector2Int> shape = new(edge);

		// Go over each row from left to right, and keep track of whether we are
		// inside the shape.
		for (int y = bounds.yMin; y < bounds.yMax; ++y)
		{
			bool inShape = false;
			for (int x = bounds.xMin; x < bounds.xMax; ++x)
			{
				Vector2Int cell = new(x, y);
				if (edge.Contains(cell))
				{
					int index = corners.IndexOf(cell);
					if (index == -1)
					{
						inShape = !inShape;
						continue;
					}

					int previousDirection = -FindVerticalDirection(index, -1, ref x);
					int nextDirection = FindVerticalDirection(index, 1, ref x);

					// If the outline continues in the same vertical direction,
					// we have crossed it. Otherwise we only touched it.
					if (previousDirection == nextDirection)
					{
						inShape = !inShape;
					}
				}
				else if (inShape)
				{
					shape.Add(cell);
				}
			}
		}

		return shape;
	}

	// Follows the outline from a corner until it leaves the row, and returns
	// whether it goes up (1) or down (-1). Moves x to the end of any horizontal
	// lines that are passed, as those are part of the edge.
	private int FindVerticalDirection(int index, int step, ref int x)
	{
		int y = corners[index].y;
		while (true)
		{
			index = (index + step + corners.Count) % corners.Count;
			if (corners[index].y != y)
			{
				return Math.Sign(corners[index].y - y);
			}

			x = Math.Max(x, corners[index].x);
		}
	}

	private HashSet<Vector2Int> GetEdge()
	{
		HashSet<Vector2Int> edge = new();
		for (int index = 0; index < corners.Count; ++index)
		{
			edge.UnionWith(GetLine(corners[index], corners[(index + 1) % corners.Count]));
		}

		return edge;
	}

	// Does not include the start point, but does include the end point.
	public static Vector2Int[] GetLine(Vector2Int start, Vector2Int end)
	{
		int deltaX = end.x - start.x;
		int deltaY = end.y - start.y;

		int steps = Math.Max(Math.Abs(deltaX), Math.Abs(deltaY));
		Vector2Int[] positions = new Vector2Int[steps];
		for (int step = 1; step <= steps; ++step)
		{
			positions[step - 1] = new(start.x + step * (deltaX / steps), start.y + step * (deltaY / steps));
		}

		return positions;
	}

	private static bool IsValidLine(Vector2Int start, Vector2Int end)
	{
		int deltaX = start.x - end.x;
		int deltaY = start.y - end.y;

		if (deltaX == 0 && deltaY == 0)
		{
			return false;
		}

		return deltaX == 0 || deltaY == 0
			|| Math.Abs(deltaX) == Math.Abs(deltaY);
	}

	// To find orientation of ordered triplet (s(tart), m(iddle), e(nd)).
	// The function returns following values
	// 0 --> s, m and e are collinear
	// 1 --> Clockwise
	// -1 --> Counterclockwise
	private static int Orientation(Vector2Int s, Vector2Int m, Vector2Int e)
	{
		return Math.Sign((m.y - s.y) * (e.x - m.x) - (m.x - s.x) * (e.y - m.y));
	}

	// Check if point lies on the segment se.
	// Note: This method only works if the points are collinear.
	private static bool OnSegment(Vector2Int s, Vector2Int e, Vector2Int point)
	{
		bool overlapX = point.x <= Math.Max(s.x, e.x) && point.x >= Math.Min(s.x, e.x);
		bool overlapY = point.y <= Math.Max(s.y, e.y) && point.y >= Math.Min(s.y, e.y);

		return overlapX && overlapY;
	}

	private bool CrossesOtherLines(Vector2Int start, Vector2Int end)
	{
		// The line that closes the outline always touches the first line.
		int startIndex = 0;
		if ((corners.Count > 2) && (end == corners[0]))
		{
			startIndex = 1;
		}

		for (int index = startIndex; index < corners.Count - 1; index++)
		{
			Vector2Int lineStart = corners[index];
			Vector2Int lineEnd = corners[index + 1];

			int o1 = Orientation(start, end, lineStart);
			int o2 = Orientation(start, end, lineEnd);
			int o3 = Orientation(lineStart, lineEnd, start);
			int o4 = Orientation(lineStart, lineEnd, end);

			if (start == lineEnd)
			{
				// Check if segment goes back on previous segment.
				// If o1 is not 0, then the segements are not on the same line.
				if (o1 != 0)
				{
					return false;
				}

				// Check direction of segments.
				int xDirection = Math.Sign(end.x - start.x);
				int yDirection = Math.Sign(end.y - start.y);

				int lineXDirection = Math.Sign(lineEnd.x - lineStart.x);
				int lineYDirection = Math.Sign(lineEnd.y - lineStart.y);

				return (xDirection != lineXDirection) || (yDirection != lineYDirection);
			}

			if (o1 != o2 && o3 != o4)
			{
				return true;
			}

			// Existing segment and new segment are on the same line.
			// Check for overlaps.
			if (o1 == 0 && OnSegment(start, end, lineStart))
			{
				return true;
			}

			if (o2 == 0 && OnSegment(start, end, lineEnd))
			{
				return true;
			}

			if (o3 == 0 && OnSegment(lineStart, lineEnd, start))
			{
				return true;
			}

			if (o4 == 0 && OnSegment(lineStart, lineEnd, end))
			{
				return true;
			}
		}

		return false;
	}
}
