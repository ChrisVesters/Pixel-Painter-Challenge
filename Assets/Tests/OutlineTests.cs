using System;
using System.Collections.Generic;

using NUnit.Framework;
using UnityEngine;

public class OutlineTests
{
	private static readonly RectInt BOUNDS = new(-6, -6, 12, 12);

	[Test]
	public void FirstCornerCanBeAnywhereInBounds()
	{
		Outline outline = new(BOUNDS, convexOnly: false);

		Assert.IsTrue(outline.CanAdd(new(-6, -6)));
		Assert.IsTrue(outline.CanAdd(new(5, 5)));
		Assert.IsFalse(outline.CanAdd(new(6, 0)));
		Assert.IsFalse(outline.CanAdd(new(0, -7)));
	}

	[TestCase(3, 0, true)]
	[TestCase(0, -3, true)]
	[TestCase(3, 3, true)]
	[TestCase(-3, 3, true)]
	[TestCase(3, 1, false)]
	[TestCase(1, 2, false)]
	[TestCase(0, 0, false)]
	public void LinesAreStraightOrDiagonal(int x, int y, bool valid)
	{
		Assert.AreEqual(valid, Create((0, 0)).CanAdd(new(x, y)));
	}

	[Test]
	public void LineCanNotCrossAnotherLine()
	{
		Outline outline = Create((0, 0), (4, 0), (4, 3), (2, 3));

		Assert.IsTrue(outline.CanAdd(new(2, 1)));
		Assert.IsFalse(outline.CanAdd(new(2, 0)), "touches the first line");
		Assert.IsFalse(outline.CanAdd(new(2, -2)), "crosses the first line");
	}

	[Test]
	public void DiagonalsCanNotCrossBetweenCells()
	{
		Outline outline = Create((0, 0), (1, 1), (1, 0));

		Assert.IsFalse(outline.CanAdd(new(0, 1)));
	}

	[TestCase(6, 0, LineProblem.OutsideGrid)]
	[TestCase(3, 1, LineProblem.WrongAngle)]
	[TestCase(2, 0, LineProblem.Crossing)]
	[TestCase(2, 1, LineProblem.None)]
	public void ExplainsWhyALineIsNotAllowed(int x, int y, LineProblem problem)
	{
		Assert.AreEqual(problem, Create((0, 0), (4, 0), (4, 3), (2, 3)).GetProblem(new(x, y)));
	}

	[Test]
	public void CanNotCloseWithTwoCorners()
	{
		Assert.AreEqual(LineProblem.TooFewCorners, Create((0, 0), (2, 0)).GetProblem(new(0, 0)));
	}

	[Test]
	public void LineCanContinueButNotGoBack()
	{
		Outline outline = Create((0, 0), (2, 0));

		Assert.IsTrue(outline.CanAdd(new(4, 0)));
		Assert.IsFalse(outline.CanAdd(new(1, 0)));
		Assert.IsFalse(outline.CanAdd(new(-2, 0)));
	}

	[Test]
	public void ClosingNeedsAtLeastThreeCorners()
	{
		Assert.IsFalse(Create((0, 0)).IsClosedBy(new(0, 0)));
		Assert.IsFalse(Create((0, 0), (2, 0)).IsClosedBy(new(0, 0)));
		Assert.IsTrue(Create((0, 0), (2, 0), (2, 2)).IsClosedBy(new(0, 0)));
	}

	[Test]
	public void ClosingLineMustBeValid()
	{
		Assert.IsFalse(Create((0, 0), (3, 0), (3, 2)).IsClosedBy(new(0, 0)));
	}

	[Test]
	public void AddRejectsInvalidCorners()
	{
		Assert.Throws<ArgumentException>(() => Create((0, 0), (3, 1)));
		Assert.Throws<ArgumentException>(() => Create((0, 0), (2, 0), (2, 2), (0, 0)));
	}

	[Test]
	public void RemoveLastGoesBackOneCorner()
	{
		Outline outline = Create((0, 0), (2, 0), (2, 2));
		outline.RemoveLast();

		Assert.AreEqual(new Vector2Int(2, 0), outline.Last);
		Assert.AreEqual(2, outline.Corners.Count);
	}

	[Test]
	public void ShapeOfOpenOutlineIsRejected()
	{
		Assert.Throws<InvalidOperationException>(() => new Outline(BOUNDS).GetShape());
		Assert.Throws<InvalidOperationException>(() => Create((0, 0), (2, 0)).GetShape());
	}

	[Test]
	public void SmallestShapeHasThreeCells()
	{
		AssertShape(Create((0, 0), (1, 0), (0, 1)),
			"#.",
			"##");
	}

	[Test]
	public void ShapeIncludesOutlineAndInside()
	{
		AssertShape(Create((0, 0), (4, 0), (4, 3), (0, 3)),
			"#####",
			"#####",
			"#####",
			"#####");
	}

	[Test]
	public void ConvexShapesAreAllowed()
	{
		Outline outline = CreateConvex((-1, -3), (1, -3), (3, -1), (3, 1), (1, 3), (-1, 3), (-3, 1), (-3, -1));

		Assert.IsTrue(outline.IsClosedBy(new(-1, -3)), "octagon");
		Assert.IsTrue(CreateConvex((0, 0), (2, 0), (4, 0), (4, 2)).CanAdd(new(0, 2)), "corner on a straight line");
	}

	[Test]
	public void InwardCornersAreRefused()
	{
		// An L: after going up, turning left again points inwards.
		Outline outline = CreateConvex((0, 0), (4, 0), (4, 2), (2, 2));

		Assert.AreEqual(LineProblem.Concave, outline.GetProblem(new(2, 4)));
		Assert.AreEqual(LineProblem.None, outline.GetProblem(new(0, 2)));
	}

	[Test]
	public void ShapesCanNotSpiralInwards()
	{
		// Every corner turns left, but the last one would be inside the shape.
		Outline outline = CreateConvex((0, 0), (4, 0), (4, 4), (0, 4), (0, 1));

		Assert.AreEqual(LineProblem.Concave, outline.GetProblem(new(3, 1)));
	}

	[Test]
	public void ShapeCanBeConcaveIfAllowed()
	{
		AssertShape(Create((0, 0), (4, 0), (4, 3), (3, 3), (3, 1), (1, 1), (1, 3), (0, 3)),
			"##.##",
			"##.##",
			"#####",
			"#####");
	}

	[Test]
	public void ShapeCanHaveDiagonals()
	{
		AssertShape(Create((2, 0), (4, 2), (2, 4), (0, 2)),
			"..#..",
			".###.",
			"#####",
			".###.",
			"..#..");
	}

	// Compares with a different way to find the cells inside a shape: count how
	// many lines there are to the right of each cell.
	[Test]
	public void RandomShapesAreFilledCorrectly()
	{
		System.Random random = new(1);
		int shapes = 0;
		while (shapes < 2000)
		{
			Outline outline = CreateRandom(random, random.Next(3, 13));
			if (!outline.IsClosedBy(outline.First))
			{
				continue;
			}

			++shapes;
			CollectionAssert.AreEquivalent(GetExpectedShape(outline), outline.GetShape(),
				"Corners: " + string.Join(" ", outline.Corners));
		}
	}

	// Most tests are about the other rules, and the fill works for any shape.
	private static Outline Create(params (int x, int y)[] corners)
	{
		return Create(false, corners);
	}

	private static Outline CreateConvex(params (int x, int y)[] corners)
	{
		return Create(true, corners);
	}

	private static Outline Create(bool convexOnly, (int x, int y)[] corners)
	{
		Outline outline = new(BOUNDS, convexOnly);
		foreach ((int x, int y) in corners)
		{
			outline.Add(new(x, y));
		}
		return outline;
	}

	private static Outline CreateRandom(System.Random random, int size)
	{
		Outline outline = new(BOUNDS, convexOnly: false);
		while (outline.Corners.Count < size)
		{
			List<Vector2Int> options = new();
			foreach (Vector2Int cell in BOUNDS.allPositionsWithin)
			{
				if (outline.CanAdd(cell) && (outline.IsEmpty || cell != outline.First))
				{
					options.Add(cell);
				}
			}

			if (options.Count == 0)
			{
				break;
			}
			outline.Add(options[random.Next(options.Count)]);
		}
		return outline;
	}

	// The rows are from top to bottom, with (0, 0) in the bottom left.
	private static void AssertShape(Outline outline, params string[] rows)
	{
		List<Vector2Int> expected = new();
		for (int row = 0; row < rows.Length; ++row)
		{
			for (int x = 0; x < rows[row].Length; ++x)
			{
				if (rows[row][x] == '#')
				{
					expected.Add(new(x, rows.Length - 1 - row));
				}
			}
		}

		CollectionAssert.AreEquivalent(expected, outline.GetShape());
	}

	private static HashSet<Vector2Int> GetExpectedShape(Outline outline)
	{
		HashSet<Vector2Int> shape = new();
		foreach (Vector2Int cell in BOUNDS.allPositionsWithin)
		{
			bool inside = false;
			for (int index = 0; index < outline.Corners.Count; ++index)
			{
				Vector2Int start = outline.Corners[index];
				Vector2Int end = outline.Corners[(index + 1) % outline.Corners.Count];

				shape.UnionWith(Outline.GetLine(start, end));
				if ((start.y > cell.y) != (end.y > cell.y))
				{
					float x = start.x + (float)(cell.y - start.y) * (end.x - start.x) / (end.y - start.y);
					inside ^= cell.x < x;
				}
			}

			if (inside)
			{
				shape.Add(cell);
			}
		}
		return shape;
	}
}
