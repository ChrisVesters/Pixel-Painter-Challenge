using System.Linq;

using NUnit.Framework;
using UnityEngine;

public class LevelSelectLayoutTests
{
	// Packs of different sizes, such that some end in the middle of a row.
	private static readonly int[] PACKS = { 10, 7, 8 };
	private const int LEVELS = 25;

	// Width and height, the unsafe area at the left, right, bottom and top, and
	// the smallest number of columns.
	[TestCase(1179, 2556, 0, 0, 102, 177, 3, TestName = "Phone")]
	[TestCase(2556, 1179, 177, 177, 63, 0, 4, TestName = "Phone, rotated")]
	[TestCase(750, 1334, 0, 0, 0, 40, 3, TestName = "Small phone")]
	[TestCase(1620, 2160, 0, 0, 40, 48, 3, TestName = "Tablet")]
	[TestCase(1920, 1080, 0, 0, 0, 0, 4, TestName = "Desktop")]
	public void ButtonsFitNextToEachOther(int width, int height, int left, int right, int bottom, int top, int minColumns)
	{
		Rect safeArea = Rect.MinMaxRect(left, bottom, width - right, height - top);
		LevelSelectLayout layout = new(new Vector2(width, height), safeArea);

		Assert.GreaterOrEqual(layout.Columns, minColumns);

		// The top bar and the list are inside the safe area, and do not overlap.
		foreach (Rect area in new[] { layout.TopBar, layout.List })
		{
			Vector2 min = area.min * layout.PixelsPerUnit + new Vector2(width, height) / 2;
			Vector2 max = area.max * layout.PixelsPerUnit + new Vector2(width, height) / 2;
			Assert.GreaterOrEqual(min.x, safeArea.xMin - 0.1f);
			Assert.GreaterOrEqual(min.y, safeArea.yMin - 0.1f);
			Assert.LessOrEqual(max.x, safeArea.xMax + 0.1f);
			Assert.LessOrEqual(max.y, safeArea.yMax + 0.1f);
		}
		Assert.LessOrEqual(layout.List.yMax, layout.TopBar.yMin);

		LevelListPlaces places = layout.PlaceLevels(PACKS);
		Assert.AreEqual(LEVELS, places.Buttons.Count);
		Assert.AreEqual(PACKS.Length, places.Headers.Count);

		Rect[] all = places.Headers.Concat(places.Buttons).ToArray();
		for (int index = 0; index < all.Length; ++index)
		{
			Rect button = all[index];
			Assert.GreaterOrEqual(button.xMin, -0.1f, $"Button {index}");
			Assert.LessOrEqual(button.xMax, layout.List.width + 0.1f, $"Button {index}");
			Assert.GreaterOrEqual(button.yMin, 0, $"Button {index}");
			Assert.LessOrEqual(button.yMax, places.Height, $"Button {index}");

			for (int other = 0; other < index; ++other)
			{
				Assert.IsFalse(button.Overlaps(all[other]), $"Parts {other} and {index} overlap");
			}
		}
	}

	[Test]
	public void ButtonsAreInOrderFromTheTopLeft()
	{
		LevelSelectLayout layout = new(new Vector2(1179, 2556), Rect.MinMaxRect(0, 102, 1179, 2379));
		LevelListPlaces places = layout.PlaceLevels(new[] { 10 });

		Assert.Less(places.Buttons[0].x, places.Buttons[1].x);
		Assert.AreEqual(places.Buttons[0].y, places.Buttons[1].y);
		Assert.Greater(places.Buttons[layout.Columns].y, places.Buttons[0].y);
	}

	[Test]
	public void EachPackStartsOnANewRowBelowItsHeader()
	{
		LevelSelectLayout layout = new(new Vector2(1179, 2556), Rect.MinMaxRect(0, 102, 1179, 2379));
		LevelListPlaces places = layout.PlaceLevels(new[] { 4, 4 });

		Assert.AreEqual(places.Buttons[0].x, places.Buttons[4].x);
		Assert.Greater(places.Headers[1].y, places.Buttons[3].yMax);
		Assert.Greater(places.Buttons[4].y, places.Headers[1].yMax);
	}

	[Test]
	public void NoLevelsNeedNoSpace()
	{
		LevelSelectLayout layout = new(new Vector2(1179, 2556), Rect.MinMaxRect(0, 0, 1179, 2556));

		Assert.AreEqual(0, layout.PlaceLevels(new int[0]).Height);
	}
}
