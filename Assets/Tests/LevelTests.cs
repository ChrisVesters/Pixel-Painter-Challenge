using System.Collections.Generic;
using System.Linq;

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

	// Every level is in a pack, and every pack can be opened: by the stars of
	// the levels before it, and with fewer than all of them.
	[Test]
	public void PacksMatchTheLevels()
	{
		LevelPack[] packs = PackFile.FromJson(Resources.Load<TextAsset>("Packs").text).packs;
		int levels = Resources.LoadAll<TextAsset>("Levels").Length;

		Assert.AreEqual(levels, packs.Sum(pack => pack.levels), "Update the levels of the packs in Packs.json");
		Assert.AreEqual(0, packs[0].stars, "The first pack must be open");

		int before = 0;
		for (int index = 0; index < packs.Length; ++index)
		{
			Assert.Greater(packs[index].levels, 0, packs[index].name);
			if (index > 0)
			{
				Assert.GreaterOrEqual(packs[index].stars, packs[index - 1].stars, $"{packs[index].name} needs fewer stars than the pack before");
				Assert.Less(packs[index].stars, before * LevelData.MAX_STARS, $"{packs[index].name} needs every star before it");
			}
			before += packs[index].levels;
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
