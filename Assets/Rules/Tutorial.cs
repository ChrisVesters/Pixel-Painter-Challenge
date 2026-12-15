using System.Collections.Generic;
using System.Linq;

using UnityEngine;

// The hints of the first levels. Which step is shown follows from how far the
// player is, so removing corners shows earlier steps again.
public static class Tutorial
{
	// More does not fit on one line above the grid.
	public const int MAX_TEXT_LENGTH = 36;

	// Strokes can not be undone, but corners of the outline in progress can.
	public const string WRONG_CORNER_TEXT = "Not quite. Tap the last corner again";
	public const string WRONG_STROKE_TEXT = "Not quite. Restart to try again";

	// The hint for a player who has painted these strokes, and has these corners
	// in the outline in progress. Null when there is nothing to show.
	public static TutorialHint GetHint(LevelData data, IReadOnlyList<Stroke> strokes, IReadOnlyList<Vector2Int> corners)
	{
		TutorialStep step = data.tutorial.FirstOrDefault(candidate => !IsDone(candidate, strokes.Count, corners.Count));
		if (step == null)
		{
			return null;
		}

		if (!step.guide)
		{
			return new TutorialHint { Text = step.text };
		}

		if (!StrokesAreOnTrack(data.solution, strokes))
		{
			return new TutorialHint { Text = WRONG_STROKE_TEXT };
		}
		if (!CornersAreOnTrack(data.solution[strokes.Count].corners, corners))
		{
			return new TutorialHint { Text = WRONG_CORNER_TEXT };
		}

		// The next corner of the solution, or its first corner to close it.
		Vector2Int[] next = data.solution[strokes.Count].corners;
		return new TutorialHint
		{
			Text = step.text,
			Cell = corners.Count < next.Length ? next[corners.Count] : next[0],
			Color = data.solution[strokes.Count].color
		};
	}

	// A step is done once the player has painted its strokes and then added
	// its corners.
	private static bool IsDone(TutorialStep step, int strokes, int corners)
	{
		return strokes > step.strokes || (strokes == step.strokes && corners >= step.corners);
	}

	// Whether the strokes so far follow the solution.
	private static bool StrokesAreOnTrack(Stroke[] solution, IReadOnlyList<Stroke> strokes)
	{
		if (strokes.Count >= solution.Length)
		{
			return false;
		}

		for (int index = 0; index < strokes.Count; ++index)
		{
			if (strokes[index].color != solution[index].color || !strokes[index].corners.SequenceEqual(solution[index].corners))
			{
				return false;
			}
		}
		return true;
	}

	// Whether the outline in progress follows the next stroke of the solution.
	private static bool CornersAreOnTrack(Vector2Int[] next, IReadOnlyList<Vector2Int> corners)
	{
		return corners.Count <= next.Length && corners.SequenceEqual(next.Take(corners.Count));
	}
}

[System.Serializable]
public class TutorialStep
{
	public string text;

	// Shown until the player has painted this many strokes, and then added
	// this many corners to the next outline.
	public int strokes;
	public int corners;

	// Whether to show the next corner and color of the solution.
	public bool guide;
}

public class TutorialHint
{
	public string Text;

	// The cell to tap next, if the tutorial guides the player.
	public Vector2Int? Cell;

	// The index of the color to paint with next, if the tutorial guides the player.
	public int? Color;
}
