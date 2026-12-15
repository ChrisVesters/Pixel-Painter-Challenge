using System;
using System.Linq;

using UnityEngine;

// The contents of a level file.
[Serializable]
public class LevelData
{
	public int width;
	public int height;

	public const int MAX_STARS = 3;

	// The most strokes to win the level with 3, 2 and 1 stars. Using up the
	// last limit without completing the picture loses.
	public int[] stars = new int[0];

	// The colors the player can use.
	public Color[] colors;

	// For every cell the index of its color. The cells are from left to right,
	// the rows from bottom to top.
	public int[] grid;

	// Hints that teach the game, in the first levels.
	public TutorialStep[] tutorial = new TutorialStep[0];

	// A way to win the level, with 3 stars.
	public Stroke[] solution = new Stroke[0];

	// The stars for winning with this many strokes.
	public int GetStars(int strokes)
	{
		return stars.Count(limit => strokes <= limit);
	}

	// The limits for a solution of the given length: the solution itself for 3
	// stars, one stroke more for 2 and two more for 1. Losing comes right after
	// that, so a mistake costs a star and two cost the level.
	public static int[] GetDefaultStars(int solutionLength)
	{
		return new[] { solutionLength, solutionLength + 1, solutionLength + 2 };
	}

	// Makes the limits valid: at least the length of the solution for 3 stars,
	// and never fewer strokes for fewer stars.
	public void FixStars()
	{
		int minimum = Math.Max(1, solution.Length);
		for (int index = 0; index < stars.Length; ++index)
		{
			stars[index] = Math.Max(stars[index], minimum);
			minimum = stars[index];
		}
	}

	public static LevelData FromJson(string json)
	{
		return JsonUtility.FromJson<LevelData>(json);
	}

	// Like JsonUtility.ToJson, but with one line per color, row and stroke, such
	// that the file stays readable.
	public string ToJson()
	{
		string[] rows = Enumerable.Range(0, height)
			.Select(y => string.Join(", ", grid.Skip(y * width).Take(width)))
			.ToArray();

		return "{\n"
			+ $"\t\"width\": {width},\n"
			+ $"\t\"height\": {height},\n"
			+ $"\t\"stars\": [{string.Join(", ", stars)}],\n"
			+ $"\t\"colors\": {ToJsonList(colors.Select(color => JsonUtility.ToJson(color)).ToArray())},\n"
			+ $"\t\"grid\": {ToJsonList(rows)},\n"
			+ (tutorial.Length == 0 ? "" : $"\t\"tutorial\": {ToJsonList(tutorial.Select(step => JsonUtility.ToJson(step)).ToArray())},\n")
			+ $"\t\"solution\": {ToJsonList(solution.Select(stroke => JsonUtility.ToJson(stroke)).ToArray())}\n"
			+ "}\n";
	}

	private static string ToJsonList(string[] lines)
	{
		return lines.Length == 0 ? "[]" : "[\n\t\t" + string.Join(",\n\t\t", lines) + "\n\t]";
	}
}

[Serializable]
public class Stroke
{
	// The index of the color.
	public int color;
	public Vector2Int[] corners;
}
