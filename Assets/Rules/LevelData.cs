using System;
using System.Linq;

using UnityEngine;

// The contents of a level file.
[Serializable]
public class LevelData
{
	public int width;
	public int height;

	public int moves;

	// The colors the player can use.
	public Color[] colors;

	// For every cell the index of its color. The cells are from left to right,
	// the rows from bottom to top.
	public int[] grid;

	// A way to win the level within the number of moves.
	public Stroke[] solution = new Stroke[0];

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
			+ $"\t\"moves\": {moves},\n"
			+ $"\t\"colors\": {ToJsonList(colors.Select(color => JsonUtility.ToJson(color)).ToArray())},\n"
			+ $"\t\"grid\": {ToJsonList(rows)},\n"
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
