using System;
using System.Collections.Generic;

using UnityEngine;

// Which levels the player has completed, and in how few strokes. Levels are
// known by their name, such that adding or reordering levels keeps the progress.
[Serializable]
public class Progress
{
	[SerializeField]
	private List<LevelResult> results = new();

	private List<LevelResult> Results => results ??= new List<LevelResult>();

	// Saved progress that can not be read is ignored, rather than blocking the game.
	public static Progress FromJson(string json)
	{
		if (string.IsNullOrEmpty(json))
		{
			return new Progress();
		}

		try
		{
			return JsonUtility.FromJson<Progress>(json) ?? new Progress();
		}
		catch (ArgumentException)
		{
			return new Progress();
		}
	}

	public string ToJson()
	{
		return JsonUtility.ToJson(this);
	}

	public bool IsCompleted(string level)
	{
		return Find(level) != null;
	}

	// The fewest strokes the level was won with, or null if it was not won yet.
	public int? GetBestStrokes(string level)
	{
		return Find(level)?.strokes;
	}

	public void Complete(string level, int strokes)
	{
		LevelResult result = Find(level);
		if (result == null)
		{
			Results.Add(new LevelResult { level = level, strokes = strokes });
		}
		else
		{
			result.strokes = Math.Min(result.strokes, strokes);
		}
	}

	// Levels are unlocked in order: the first one, and every level after a
	// completed one. A completed level stays unlocked, even if one before it
	// was added later.
	public bool IsUnlocked(IReadOnlyList<string> levels, int index)
	{
		return index == 0 || IsCompleted(levels[index]) || IsCompleted(levels[index - 1]);
	}

	// The first level that can be played but is not completed yet, or the last
	// level if all of them are.
	public int GetNextLevel(IReadOnlyList<string> levels)
	{
		for (int index = 0; index < levels.Count; ++index)
		{
			if (IsUnlocked(levels, index) && !IsCompleted(levels[index]))
			{
				return index;
			}
		}

		return Math.Max(0, levels.Count - 1);
	}

	private LevelResult Find(string level)
	{
		return Results.Find(result => result.level == level);
	}
}

[Serializable]
public class LevelResult
{
	// The name of the level file.
	public string level;
	public int strokes;
}
