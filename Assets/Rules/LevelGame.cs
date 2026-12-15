using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

public enum LevelState
{
	Playing,
	Won,
	Lost
}

// The state of a level that is being played, and the rules to change it.
public class LevelGame
{
	// The color of cells that have not been painted yet. Cells that should have
	// this color are correct from the start.
	public static readonly Color Unpainted = Color.white;

	public RectInt Bounds { get; }
	public LevelState State { get; private set; } = LevelState.Playing;
	public int MovesUsed { get; private set; }

	// The most strokes for 3, 2 and 1 stars.
	public IReadOnlyList<int> StarLimits { get; }

	// Strokes left before the level is lost.
	public int MovesLeft => StarLimits[StarLimits.Count - 1] - MovesUsed;

	// The stars that were earned, or while playing the stars that can still be
	// earned, which needs at least one more stroke.
	public int Stars => State switch
	{
		LevelState.Won => StarLimits.Count(limit => MovesUsed <= limit),
		LevelState.Lost => 0,
		_ => StarLimits.Count(limit => MovesUsed < limit)
	};

	// Strokes left before a star is lost, or before the level is lost if only
	// one star is left.
	public int MovesLeftForStars => Stars == 0 ? 0 : StarLimits[StarLimits.Count - Stars] - MovesUsed;
	public int CorrectCells { get; private set; }
	public int TotalCells => Bounds.width * Bounds.height;
	public bool CanUndo => lastStroke != null && State != LevelState.Won;

	private readonly Dictionary<Vector2Int, Color> targetColors = new();
	private readonly Dictionary<Vector2Int, Color> colors = new();

	// The cells in the last stroke, with the color they had before.
	// Null if there is nothing to undo: only the last stroke can be undone.
	private Dictionary<Vector2Int, Color> lastStroke = null;

	public LevelGame(LevelData data)
	{
		Bounds = new RectInt(0, 0, data.width, data.height);

		if (data.stars == null || data.stars.Length != LevelData.MAX_STARS || data.stars[0] < 1
			|| data.stars.Zip(data.stars.Skip(1), (fewer, more) => fewer > more).Any(wrong => wrong))
		{
			throw new ArgumentException($"Level needs {LevelData.MAX_STARS} star limits of at least 1, from most to fewest stars");
		}
		StarLimits = data.stars.ToArray();

		if (data.grid.Length != TotalCells)
		{
			throw new ArgumentException($"Level has {data.grid.Length} cells instead of {TotalCells}");
		}

		for (int index = 0; index < data.grid.Length; ++index)
		{
			Vector2Int cell = new(index % data.width, index / data.width);
			targetColors[cell] = data.colors[data.grid[index]];
			colors[cell] = Unpainted;

			if (IsCorrect(cell))
			{
				++CorrectCells;
			}
		}
	}

	public Color GetTargetColor(Vector2Int cell)
	{
		return targetColors[cell];
	}

	public Color GetColor(Vector2Int cell)
	{
		return colors[cell];
	}

	public void Paint(IEnumerable<Vector2Int> cells, Color color)
	{
		if (State != LevelState.Playing)
		{
			throw new InvalidOperationException("The level is over");
		}

		lastStroke = new Dictionary<Vector2Int, Color>();
		foreach (Vector2Int cell in cells)
		{
			lastStroke.TryAdd(cell, colors[cell]);
			SetColor(cell, color);
		}
		++MovesUsed;

		// Check for a win first: the last move can still complete the picture.
		if (CorrectCells == TotalCells)
		{
			State = LevelState.Won;
		}
		else if (MovesLeft <= 0)
		{
			State = LevelState.Lost;
		}
	}

	// Undoing is free: the move is given back.
	public void Undo()
	{
		if (!CanUndo)
		{
			throw new InvalidOperationException("There is nothing to undo");
		}

		foreach (KeyValuePair<Vector2Int, Color> cell in lastStroke)
		{
			SetColor(cell.Key, cell.Value);
		}

		lastStroke = null;
		--MovesUsed;
		State = LevelState.Playing;
	}

	// Keeps the number of correct cells up to date.
	private void SetColor(Vector2Int cell, Color color)
	{
		bool wasCorrect = IsCorrect(cell);
		colors[cell] = color;
		bool isCorrect = IsCorrect(cell);

		if (isCorrect && !wasCorrect)
		{
			++CorrectCells;
		}
		else if (!isCorrect && wasCorrect)
		{
			--CorrectCells;
		}
	}

	private bool IsCorrect(Vector2Int cell)
	{
		return colors[cell] == targetColors[cell];
	}
}
