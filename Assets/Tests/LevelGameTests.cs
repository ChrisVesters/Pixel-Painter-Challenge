using System;

using NUnit.Framework;
using UnityEngine;

public class LevelGameTests
{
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
	public void GridMustMatchTheSize()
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

	// Creates a level of 2 by 2 cells, from left to right and bottom to top.
	private static LevelGame Create(int moves, params Color[] cells)
	{
		int[] grid = new int[cells.Length];
		for (int index = 0; index < grid.Length; ++index)
		{
			grid[index] = index;
		}

		return new LevelGame(new LevelData { width = 2, height = 2, moves = moves, colors = cells, grid = grid });
	}
}
