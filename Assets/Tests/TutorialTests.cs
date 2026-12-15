using System.Collections.Generic;

using NUnit.Framework;
using UnityEngine;

public class TutorialTests
{
	private static readonly Vector2Int[] SQUARE = { new(0, 0), new(2, 0), new(2, 2), new(0, 2) };
	private static readonly Vector2Int[] TRIANGLE = { new(0, 0), new(2, 0), new(0, 2) };

	[Test]
	public void StepsFollowTheProgress()
	{
		LevelData data = Create(false);

		Assert.AreEqual("Start", Hint(data, 0, 0).Text);
		Assert.AreEqual("Corner", Hint(data, 0, 1).Text);
		Assert.AreEqual("Corner", Hint(data, 0, 3).Text);
		Assert.AreEqual("Second", Hint(data, 1, 0).Text);
		Assert.AreEqual("Second", Hint(data, 1, 2).Text);
		Assert.IsNull(Hint(data, 2, 0));
	}

	[Test]
	public void StepsWithoutGuideShowNoCell()
	{
		TutorialHint hint = Hint(Create(false), 0, 0);

		Assert.IsNull(hint.Cell);
		Assert.IsNull(hint.Color);
	}

	[Test]
	public void GuideShowsTheNextCornerAndColor()
	{
		LevelData data = Create(true);

		Assert.AreEqual(SQUARE[0], Hint(data, 0, 0).Cell);
		Assert.AreEqual(SQUARE[2], Hint(data, 0, 2).Cell);
		Assert.AreEqual(0, Hint(data, 0, 2).Color);
		Assert.AreEqual(TRIANGLE[1], Hint(data, 1, 1).Cell);
		Assert.AreEqual(1, Hint(data, 1, 1).Color);
	}

	[Test]
	public void GuideClosesOnTheFirstCorner()
	{
		Assert.AreEqual(SQUARE[0], Hint(Create(true), 0, 4).Cell);
	}

	[Test]
	public void GuideNoticesAWrongCorner()
	{
		LevelData data = Create(true);
		TutorialHint hint = Tutorial.GetHint(data, new List<Stroke>(), new[] { SQUARE[0], SQUARE[3] });

		Assert.AreEqual(Tutorial.WRONG_CORNER_TEXT, hint.Text);
		Assert.IsNull(hint.Cell);
	}

	[Test]
	public void GuideNoticesAWrongStroke()
	{
		LevelData data = Create(true);
		Stroke wrongColor = new() { color = 1, corners = SQUARE };
		TutorialHint hint = Tutorial.GetHint(data, new[] { wrongColor }, new Vector2Int[0]);

		Assert.AreEqual(Tutorial.WRONG_STROKE_TEXT, hint.Text);
	}

	[Test]
	public void LevelsWithoutTutorialHaveNoHints()
	{
		LevelData data = Create(true);
		data.tutorial = new TutorialStep[0];

		Assert.IsNull(Hint(data, 0, 0));
	}

	// The solution paints a square and then a triangle in the second color.
	private static LevelData Create(bool guide)
	{
		return new LevelData
		{
			solution = new[]
			{
				new Stroke { color = 0, corners = SQUARE },
				new Stroke { color = 1, corners = TRIANGLE }
			},
			tutorial = new[]
			{
				new TutorialStep { text = "Start", strokes = 0, corners = 1, guide = guide },
				new TutorialStep { text = "Corner", strokes = 0, corners = 4, guide = guide },
				new TutorialStep { text = "Second", strokes = 2, corners = 0, guide = guide }
			}
		};
	}

	// Follows the solution for the given number of strokes and corners.
	private static TutorialHint Hint(LevelData data, int strokes, int corners)
	{
		List<Stroke> painted = new();
		for (int index = 0; index < strokes; ++index)
		{
			painted.Add(data.solution[index]);
		}

		Vector2Int[] outline = new Vector2Int[corners];
		if (strokes < data.solution.Length)
		{
			for (int index = 0; index < corners; ++index)
			{
				outline[index] = data.solution[strokes].corners[index % data.solution[strokes].corners.Length];
			}
		}
		return Tutorial.GetHint(data, painted, outline);
	}
}
