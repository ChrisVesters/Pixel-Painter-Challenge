using System;
using System.Collections.Generic;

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
	public int MovesLeft { get; private set; }
	public int CorrectCells { get; private set; }
	public int TotalCells => Bounds.width * Bounds.height;
	public bool CanUndo => lastStroke != null && State != LevelState.Won;

	private readonly Dictionary<Vector2Int, Color> targetColors = new();
	private readonly Dictionary<Vector2Int, Color> colors = new();

	// The cells in the last stroke, with the color they had before.
	// Null if there is nothing to undo: only the last stroke can be undone.
	private Dictionary<Vector2Int, Color> lastStroke = null;

	public LevelGame(LevelData data, RectInt bounds)
	{
		Bounds = bounds;
		MovesLeft = data.moves;

		if (data.grid.Length != TotalCells)
		{
			throw new ArgumentException($"Level has {data.grid.Length} cells instead of {TotalCells}");
		}

		for (int index = 0; index < data.grid.Length; ++index)
		{
			Vector2Int cell = new(bounds.xMin + index % bounds.width, bounds.yMin + index / bounds.width);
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
		--MovesLeft;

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
		++MovesLeft;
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
