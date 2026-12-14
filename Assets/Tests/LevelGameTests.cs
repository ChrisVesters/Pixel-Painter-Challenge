using System;
using System.Collections.Generic;

using NUnit.Framework;
using UnityEngine;

public class LevelGameTests
{
	private static readonly RectInt BOUNDS = new(0, 0, 2, 2);

	private static readonly Vector2Int BOTTOM_LEFT = new(0, 0);
	private static readonly Vector2Int BOTTOM_RIGHT = new(1, 0);
	private static readonly Vector2Int TOP_LEFT = new(0, 1);
	private static readonly Vector2Int TOP_RIGHT = new(1, 1);
	private static readonly Vector2Int[] ALL = { BOTTOM_LEFT, BOTTOM_RIGHT, TOP_LEFT, TOP_RIGHT };

	[Test]
	public void GridStartsAtTheBottomLeft()
	{
		LevelGame game = Create(1, Color.red, Color.blue, Color.green, Color.yellow);

		Assert.AreEqual(Color.red, game.GetTargetColor(BOTTOM_LEFT));
		Assert.AreEqual(Color.blue, game.GetTargetColor(BOTTOM_RIGHT));
		Assert.AreEqual(Color.green, game.GetTargetColor(TOP_LEFT));
		Assert.AreEqual(Color.yellow, game.GetTargetColor(TOP_RIGHT));
	}

	[Test]
	public void GridMustMatchTheBounds()
	{
		Assert.Throws<ArgumentException>(() => Create(1, Color.red));
	}

	[Test]
	public void WhiteCellsAreCorrectFromTheStart()
	{
		LevelGame game = Create(3, Color.white, Color.red, Color.red, Color.red);
		Assert.AreEqual(1, game.CorrectCells);

		game.Paint(ALL, Color.blue);
		Assert.AreEqual(0, game.CorrectCells);
	}

	[Test]
	public void PaintCountsCorrectCellsAndUsesAMove()
	{
		LevelGame game = Create(3, Color.red, Color.red, Color.blue, Color.blue);
		game.Paint(new[] { BOTTOM_LEFT, TOP_LEFT }, Color.red);

		Assert.AreEqual(Color.red, game.GetColor(TOP_LEFT));
		Assert.AreEqual(Color.white, game.GetColor(TOP_RIGHT));
		Assert.AreEqual(1, game.CorrectCells);
		Assert.AreEqual(2, game.MovesLeft);
		Assert.AreEqual(LevelState.Playing, game.State);
	}

	[Test]
	public void PaintCanMakeCorrectCellsWrong()
	{
		LevelGame game = Create(3, Color.red, Color.red, Color.blue, Color.blue);
		game.Paint(ALL, Color.red);
		game.Paint(ALL, Color.green);

		Assert.AreEqual(0, game.CorrectCells);
	}

	[Test]
	public void CompletingThePictureWins()
	{
		LevelGame game = Create(2, Color.red, Color.red, Color.red, Color.red);
		game.Paint(ALL, Color.red);

		Assert.AreEqual(LevelState.Won, game.State);
		Assert.AreEqual(1, game.MovesLeft);
		Assert.IsFalse(game.CanUndo);
	}

	[Test]
	public void CompletingThePictureWithTheLastMoveWins()
	{
		LevelGame game = Create(1, Color.red, Color.red, Color.red, Color.red);
		game.Paint(ALL, Color.red);

		Assert.AreEqual(LevelState.Won, game.State);
	}

	[Test]
	public void RunningOutOfMovesLoses()
	{
		LevelGame game = Create(1, Color.red, Color.red, Color.red, Color.red);
		game.Paint(ALL, Color.blue);

		Assert.AreEqual(LevelState.Lost, game.State);
		Assert.Throws<InvalidOperationException>(() => game.Paint(ALL, Color.red));
	}

	[Test]
	public void UndoRestoresTheLastStroke()
	{
		LevelGame game = Create(3, Color.red, Color.red, Color.blue, Color.blue);
		game.Paint(new[] { BOTTOM_LEFT, BOTTOM_RIGHT }, Color.red);
		game.Paint(ALL, Color.green);
		game.Undo();

		Assert.AreEqual(Color.red, game.GetColor(BOTTOM_LEFT));
		Assert.AreEqual(Color.white, game.GetColor(TOP_LEFT));
		Assert.AreEqual(2, game.CorrectCells);
		Assert.AreEqual(2, game.MovesLeft);
	}

	[Test]
	public void OnlyTheLastStrokeCanBeUndone()
	{
		LevelGame game = Create(5, Color.red, Color.red, Color.red, Color.red);
		Assert.IsFalse(game.CanUndo);

		game.Paint(ALL, Color.blue);
		game.Paint(ALL, Color.green);
		game.Undo();
		Assert.IsFalse(game.CanUndo);
		Assert.Throws<InvalidOperationException>(() => game.Undo());

		game.Paint(ALL, Color.green);
		Assert.IsTrue(game.CanUndo);
	}

	[Test]
	public void UndoAfterLosingContinuesTheLevel()
	{
		LevelGame game = Create(1, Color.red, Color.red, Color.red, Color.red);
		game.Paint(ALL, Color.blue);
		game.Undo();
		Assert.AreEqual(LevelState.Playing, game.State);

		game.Paint(ALL, Color.red);
		Assert.AreEqual(LevelState.Won, game.State);
	}

	[Test]
	public void ShippedLevelCanBeWon()
	{
		RectInt bounds = new(-6, -6, 12, 12);
		LevelData data = JsonUtility.FromJson<LevelData>(Resources.Load<TextAsset>("Level").text);
		LevelGame game = new(data, bounds);

		Paint(game, data.colors[4], (-6, -6), (-5, -6), (-5, 5), (-6, 5));
		Paint(game, data.colors[0], (-5, -6), (5, -6), (5, 5), (-5, 5));
		Paint(game, data.colors[1], (2, -6), (3, -6), (3, 5), (2, 5));

		// A zigzag that goes up on the left and back down on the right.
		List<(int, int)> zigzag = new();
		for (int row = 0; row < 12; ++row)
		{
			zigzag.Add((row % 2 == 0 ? -4 : -5, row - 6));
		}
		for (int row = 11; row >= 0; --row)
		{
			zigzag.Add((row % 2 == 0 ? -3 : -4, row - 6));
		}
		Paint(game, data.colors[1], zigzag.ToArray());

		Assert.AreEqual(LevelState.Won, game.State);
	}

	private static void Paint(LevelGame game, Color color, params (int x, int y)[] corners)
	{
		Outline outline = new(game.Bounds);
		foreach ((int x, int y) in corners)
		{
			outline.Add(new(x, y));
		}
		game.Paint(outline.GetShape(), color);
	}

	// Creates a level of 2 by 2 cells, from left to right and bottom to top.
	private static LevelGame Create(int moves, params Color[] cells)
	{
		int[] grid = new int[cells.Length];
		for (int index = 0; index < grid.Length; ++index)
		{
			grid[index] = index;
		}

		return new LevelGame(new LevelData { moves = moves, colors = cells, grid = grid }, BOUNDS);
	}
}
