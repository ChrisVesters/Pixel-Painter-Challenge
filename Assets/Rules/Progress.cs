using System;
using System.Collections.Generic;

using UnityEngine;

// Which levels the player has completed, and in how few strokes. Levels are
// known by their name, such that adding or reordering levels keeps the progress.
// LevelList decides from this which levels can be played.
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
