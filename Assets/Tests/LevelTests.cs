using System.Collections.Generic;

using NUnit.Framework;
using UnityEngine;

// Checks the levels that are part of the game.
public class LevelTests
{
	private static IEnumerable<string> Levels()
	{
		foreach (TextAsset level in Resources.LoadAll<TextAsset>("Levels"))
		{
			yield return level.name;
		}
	}

	[TestCaseSource(nameof(Levels))]
	public void SolutionWins(string level)
	{
		LevelData data = Load(level);
		Assert.IsNotEmpty(data.solution, "Play the level, and save the solution from the Levels window");

		LevelGame game = new(data);
		foreach (Stroke stroke in data.solution)
		{
			Assert.AreEqual(LevelState.Playing, game.State, "The solution has too many strokes");

			Outline outline = new(game.Bounds);
			outline.AddRange(stroke.corners);
			game.Paint(outline.GetShape(), data.colors[stroke.color]);
		}

		Assert.AreEqual(LevelState.Won, game.State);
		Assert.AreEqual(LevelData.MAX_STARS, game.Stars, "The solution must earn 3 stars");
	}

	[TestCaseSource(nameof(Levels))]
	public void LevelIsNotWonAtTheStart(string level)
	{
		LevelGame game = new(Load(level));

		Assert.Less(game.CorrectCells, game.TotalCells);
	}

	[TestCaseSource(nameof(Levels))]
	public void TutorialFitsTheLevel(string level)
	{
		LevelData data = Load(level);
		foreach (TutorialStep step in data.tutorial)
		{
			Assert.LessOrEqual(step.text.Length, Tutorial.MAX_TEXT_LENGTH, $"Too long to fit: {step.text}");
			Assert.LessOrEqual(step.strokes, data.solution.Length, $"The solution does not get to: {step.text}");
		}
	}

	[TestCaseSource(nameof(Levels))]
	public void SavingKeepsTheContents(string level)
	{
		LevelData data = Load(level);

		Assert.AreEqual(JsonUtility.ToJson(data), JsonUtility.ToJson(LevelData.FromJson(data.ToJson())));
	}

	private static LevelData Load(string level)
	{
		return LevelData.FromJson(Resources.Load<TextAsset>("Levels/" + level).text);
	}
}
