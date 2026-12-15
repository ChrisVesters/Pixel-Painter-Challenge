using NUnit.Framework;

public class ProgressTests
{
	private static readonly string[] LEVELS = { "01 First", "02 Second", "03 Third" };

	[Test]
	public void OnlyTheFirstLevelIsUnlockedAtTheStart()
	{
		Progress progress = new();

		Assert.IsTrue(progress.IsUnlocked(LEVELS, 0));
		Assert.IsFalse(progress.IsUnlocked(LEVELS, 1));
		Assert.IsFalse(progress.IsUnlocked(LEVELS, 2));
		Assert.IsNull(progress.GetBestStrokes(LEVELS[0]));
		Assert.AreEqual(0, progress.GetNextLevel(LEVELS));
	}

	[Test]
	public void CompletingALevelUnlocksTheNextOne()
	{
		Progress progress = new();
		progress.Complete(LEVELS[0], 3);

		Assert.IsTrue(progress.IsCompleted(LEVELS[0]));
		Assert.IsTrue(progress.IsUnlocked(LEVELS, 1));
		Assert.IsFalse(progress.IsUnlocked(LEVELS, 2));
		Assert.AreEqual(1, progress.GetNextLevel(LEVELS));
	}

	[Test]
	public void CompletedLevelsStayUnlocked()
	{
		// For example when a level is added before a completed one.
		Progress progress = new();
		progress.Complete(LEVELS[2], 3);

		Assert.IsTrue(progress.IsUnlocked(LEVELS, 2));
		Assert.IsFalse(progress.IsUnlocked(LEVELS, 1));
	}

	[Test]
	public void KeepsTheFewestStrokes()
	{
		Progress progress = new();
		progress.Complete(LEVELS[0], 4);
		progress.Complete(LEVELS[0], 2);
		progress.Complete(LEVELS[0], 3);

		Assert.AreEqual(2, progress.GetBestStrokes(LEVELS[0]));
	}

	[Test]
	public void NextLevelIsTheLastOneWhenAllAreCompleted()
	{
		Progress progress = new();
		foreach (string level in LEVELS)
		{
			progress.Complete(level, 1);
		}

		Assert.AreEqual(2, progress.GetNextLevel(LEVELS));
	}

	[Test]
	public void SavingKeepsTheResults()
	{
		Progress progress = new();
		progress.Complete(LEVELS[0], 3);
		progress.Complete(LEVELS[1], 5);

		Progress loaded = Progress.FromJson(progress.ToJson());

		Assert.AreEqual(3, loaded.GetBestStrokes(LEVELS[0]));
		Assert.AreEqual(5, loaded.GetBestStrokes(LEVELS[1]));
		Assert.IsFalse(loaded.IsCompleted(LEVELS[2]));
	}

	[TestCase("", TestName = "Nothing saved")]
	[TestCase("{}", TestName = "Empty object")]
	[TestCase("not json", TestName = "Damaged")]
	public void UnreadableProgressStartsOver(string json)
	{
		Progress progress = Progress.FromJson(json);

		Assert.IsFalse(progress.IsCompleted(LEVELS[0]));
		Assert.AreEqual(0, progress.GetNextLevel(LEVELS));
	}
}
