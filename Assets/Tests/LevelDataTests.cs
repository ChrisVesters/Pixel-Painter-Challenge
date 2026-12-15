using NUnit.Framework;

public class LevelDataTests
{
	[TestCase(1, 3)]
	[TestCase(3, 3)]
	[TestCase(4, 2)]
	[TestCase(5, 1)]
	[TestCase(6, 1)]
	[TestCase(7, 0)]
	public void StarsDependOnTheStrokes(int strokes, int stars)
	{
		LevelData data = new() { stars = LevelData.GetDefaultStars(3) };

		Assert.AreEqual(new[] { 3, 4, 6 }, data.stars);
		Assert.AreEqual(stars, data.GetStars(strokes));
	}

	[Test]
	public void FixStarsAllowsTheSolution()
	{
		LevelData data = new() { stars = new[] { 2, 5, 3 }, solution = new Stroke[4] };
		data.FixStars();

		Assert.AreEqual(new[] { 4, 5, 5 }, data.stars);
	}

	[Test]
	public void FixStarsNeedsAtLeastOneStroke()
	{
		LevelData data = new() { stars = new[] { 0, 0, 2 } };
		data.FixStars();

		Assert.AreEqual(new[] { 1, 1, 2 }, data.stars);
	}
}
