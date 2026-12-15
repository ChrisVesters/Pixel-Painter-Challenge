using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;
using UnityEngine;

public class AnimationTimingTests
{
	[Test]
	public void FillStartsInTheMiddle()
	{
		List<Vector2Int> shape = new();
		foreach (Vector2Int cell in new RectInt(0, 0, 5, 5).allPositionsWithin)
		{
			shape.Add(cell);
		}

		Dictionary<Vector2Int, float> delays = AnimationTiming.GetFillDelays(shape);

		Assert.AreEqual(0, delays[new Vector2Int(2, 2)]);
		Assert.Greater(delays[new Vector2Int(0, 0)], delays[new Vector2Int(1, 1)]);
		Assert.AreEqual(delays[new Vector2Int(0, 0)], delays[new Vector2Int(4, 4)], 0.0001f);
	}

	[Test]
	public void FillOfTheLargestLevelIsQuick()
	{
		List<Vector2Int> shape = new();
		foreach (Vector2Int cell in new RectInt(0, 0, LevelImporter.MAX_SIZE, LevelImporter.MAX_SIZE).allPositionsWithin)
		{
			shape.Add(cell);
		}

		Assert.Less(AnimationTiming.GetFillDuration(AnimationTiming.GetFillDelays(shape)), 0.6f);
	}

	[Test]
	public void EmptyFillTakesNoTime()
	{
		Assert.AreEqual(0, AnimationTiming.GetFillDuration(AnimationTiming.GetFillDelays(new List<Vector2Int>())));
	}

	[Test]
	public void RevealSweepsFromTheBottomLeft()
	{
		RectInt bounds = new(0, 0, 6, 4);

		Assert.AreEqual(0, AnimationTiming.GetRevealDelay(new Vector2Int(0, 0), bounds));
		Assert.AreEqual(AnimationTiming.RevealDuration - AnimationTiming.FADE_DURATION,
			AnimationTiming.GetRevealDelay(new Vector2Int(5, 3), bounds), 0.0001f);
	}

	[Test]
	public void PopSettlesAtFullSize()
	{
		Assert.AreEqual(0.5f, AnimationTiming.GetPopScale(0), 0.0001f);
		Assert.AreEqual(1, AnimationTiming.GetPopScale(1), 0.0001f);
		Assert.Greater(Enumerable.Range(1, 9).Max(step => AnimationTiming.GetPopScale(step / 10f)), 1);
	}
}
