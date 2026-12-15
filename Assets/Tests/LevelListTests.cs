using System.Linq;

using NUnit.Framework;

public class LevelListTests
{
	// Two packs of two levels: the second opens at 4 stars.
	private static readonly string[] NAMES = { "1 A", "2 B", "3 C", "4 D" };
	private static readonly int[] LIMITS = { 2, 3, 5 };

	private static LevelList Create(params LevelPack[] packs)
	{
		return new LevelList(NAMES, NAMES.Select(_ => LIMITS).ToArray(), packs);
	}

	private static LevelList CreateTwoPacks()
	{
		return Create(
			new LevelPack { name = "One", levels = 2, stars = 0 },
			new LevelPack { name = "Two", levels = 2, stars = 4 });
	}

	[Test]
	public void OnlyTheFirstLevelIsUnlockedAtTheStart()
	{
		LevelList levels = CreateTwoPacks();
		Progress progress = new();

		Assert.IsTrue(levels.IsUnlocked(progress, 0));
		Assert.IsFalse(levels.IsUnlocked(progress, 1));
		Assert.IsFalse(levels.IsUnlocked(progress, 2));
		Assert.AreEqual(0, levels.GetNextLevel(progress));
	}

	[Test]
	public void CompletingALevelUnlocksTheNextOneInThePack()
	{
		LevelList levels = CreateTwoPacks();
		Progress progress = new();
		progress.Complete(NAMES[0], 5);

		Assert.IsTrue(levels.IsUnlocked(progress, 1));
		Assert.AreEqual(1, levels.GetNextLevel(progress));
	}

	[Test]
	public void APackOpensWithEnoughStars()
	{
		LevelList levels = CreateTwoPacks();
		Progress progress = new();
		progress.Complete(NAMES[0], 2);
		progress.Complete(NAMES[1], 5);

		// 3 + 1 stars: enough, even though the second level only earned one.
		Assert.AreEqual(4, levels.GetTotalStars(progress));
		Assert.IsTrue(levels.IsPackOpen(progress, 1));
		Assert.IsTrue(levels.IsUnlocked(progress, 2));
		Assert.IsFalse(levels.IsUnlocked(progress, 3));
		Assert.AreEqual(2, levels.GetNextLevel(progress));
	}

	[Test]
	public void APackStaysClosedWithTooFewStars()
	{
		LevelList levels = CreateTwoPacks();
		Progress progress = new();
		progress.Complete(NAMES[0], 5);
		progress.Complete(NAMES[1], 5);

		Assert.AreEqual(2, levels.GetTotalStars(progress));
		Assert.IsFalse(levels.IsPackOpen(progress, 1));
		Assert.IsFalse(levels.IsUnlocked(progress, 2));
		// Nothing new to play: the last unlocked level.
		Assert.AreEqual(1, levels.GetNextLevel(progress));
	}

	[Test]
	public void ImprovingALevelCanOpenAPack()
	{
		LevelList levels = CreateTwoPacks();
		Progress progress = new();
		progress.Complete(NAMES[0], 5);
		progress.Complete(NAMES[1], 5);
		progress.Complete(NAMES[0], 2);

		Assert.IsTrue(levels.IsPackOpen(progress, 1));
	}

	[Test]
	public void CompletedLevelsStayUnlocked()
	{
		// For example when the packs change.
		LevelList levels = CreateTwoPacks();
		Progress progress = new();
		progress.Complete(NAMES[3], 2);

		Assert.IsTrue(levels.IsUnlocked(progress, 3));
		Assert.IsFalse(levels.IsUnlocked(progress, 2));
	}

	[Test]
	public void CountsTheStarsPerPack()
	{
		LevelList levels = CreateTwoPacks();
		Progress progress = new();
		progress.Complete(NAMES[0], 2);
		progress.Complete(NAMES[2], 3);

		Assert.AreEqual(3, levels.GetPackStars(progress, 0));
		Assert.AreEqual(2, levels.GetPackStars(progress, 1));
		Assert.AreEqual(6, levels.GetMaxPackStars(1));
	}

	[Test]
	public void LevelsAfterTheLastPackAreAddedToIt()
	{
		LevelList levels = Create(new LevelPack { name = "One", levels = 3, stars = 0 });

		Assert.AreEqual(4, levels.GetLevelCount(0));
		Assert.AreEqual(0, levels.GetPack(3));
	}

	[Test]
	public void PacksWithMoreLevelsThanThereAreEndWithTheLevels()
	{
		LevelList levels = Create(
			new LevelPack { name = "One", levels = 3, stars = 0 },
			new LevelPack { name = "Two", levels = 3, stars = 0 });

		Assert.AreEqual(3, levels.GetLevelCount(0));
		Assert.AreEqual(1, levels.GetLevelCount(1));
	}

	[Test]
	public void WithoutPacksAllLevelsAreInOne()
	{
		LevelList levels = Create();

		Assert.AreEqual(1, levels.Packs.Count);
		Assert.AreEqual(4, levels.GetLevelCount(0));
	}

	[Test]
	public void LevelsAreSortedByTheirNumber()
	{
		string[] sorted = LevelList.Sort(new[] { "100 Crab", "11 Tulip", "9 Pine", "10 Boat", "Extra" }).ToArray();

		CollectionAssert.AreEqual(new[] { "9 Pine", "10 Boat", "11 Tulip", "100 Crab", "Extra" }, sorted);
	}

	[Test]
	public void ShowcaseIsTheFirstPackAtTheStart()
	{
		LevelList levels = CreateTwoPacks();

		CollectionAssert.AreEqual(new[] { 0, 1 }, levels.GetShowcaseLevels(new Progress()));
	}

	[Test]
	public void ShowcaseIsTheUnlockedLevelsOnceThereAreEnough()
	{
		string[] names = Enumerable.Range(1, 8).Select(number => $"{number} L").ToArray();
		LevelList levels = new(names, names.Select(_ => LIMITS).ToArray(), new LevelPack[0]);
		Progress progress = new();
		for (int level = 0; level < 5; ++level)
		{
			progress.Complete(names[level], 2);
		}

		CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, levels.GetShowcaseLevels(progress));
	}
}
