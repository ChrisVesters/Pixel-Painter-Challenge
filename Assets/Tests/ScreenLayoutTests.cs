using NUnit.Framework;
using UnityEngine;

public class ScreenLayoutTests
{
	// Width and height, and the unsafe area at the left, right, bottom and top.
	[TestCase(1179, 2556, 0, 0, 102, 177, false, TestName = "Phone")]
	[TestCase(2556, 1179, 177, 177, 63, 0, true, TestName = "Phone, rotated")]
	[TestCase(750, 1334, 0, 0, 0, 40, false, TestName = "Small phone")]
	[TestCase(1334, 750, 0, 0, 0, 0, true, TestName = "Small phone, rotated")]
	[TestCase(1080, 2640, 0, 0, 60, 120, false, TestName = "Very tall phone")]
	[TestCase(1620, 2160, 0, 0, 40, 48, false, TestName = "Tablet")]
	[TestCase(2160, 1620, 0, 0, 40, 48, true, TestName = "Tablet, rotated")]
	[TestCase(1000, 1000, 0, 0, 0, 0, null, TestName = "Square window")]
	[TestCase(1920, 1080, 0, 0, 0, 0, true, TestName = "Desktop")]
	public void EverythingFits(int width, int height, int left, int right, int bottom, int top, bool? isWide)
	{
		Rect safeArea = Rect.MinMaxRect(left, bottom, width - right, height - top);
		ScreenLayout layout = new(new Vector2(width, height), safeArea);

		if (isWide.HasValue)
		{
			Assert.AreEqual(isWide.Value, layout.IsWide);
		}

		Rect[] areas = { layout.TopBar, layout.Preview, layout.Left, layout.Right, layout.Track, layout.Message, layout.Grid, layout.Bottom };
		for (int index = 0; index < areas.Length; ++index)
		{
			Rect area = areas[index];
			Assert.Greater(area.width, 0, $"Area {index}");
			Assert.Greater(area.height, 0, $"Area {index}");

			Vector2 min = area.min * layout.PixelsPerUnit + new Vector2(width, height) / 2;
			Vector2 max = area.max * layout.PixelsPerUnit + new Vector2(width, height) / 2;
			Assert.GreaterOrEqual(min.x, safeArea.xMin - 0.1f, $"Area {index}");
			Assert.GreaterOrEqual(min.y, safeArea.yMin - 0.1f, $"Area {index}");
			Assert.LessOrEqual(max.x, safeArea.xMax + 0.1f, $"Area {index}");
			Assert.LessOrEqual(max.y, safeArea.yMax + 0.1f, $"Area {index}");

			for (int other = 0; other < index; ++other)
			{
				Assert.IsFalse(Shrink(area).Overlaps(Shrink(areas[other])), $"Areas {other} and {index} overlap");
			}
		}
	}

	[Test]
	public void GridUsesMostOfTheWidthOfAPhone()
	{
		ScreenLayout layout = new(new Vector2(1179, 2556), Rect.MinMaxRect(0, 102, 1179, 2379));

		Assert.Greater(layout.Grid.width * layout.PixelsPerUnit, 0.9f * 1179);
	}

	// Areas can touch, and the calculations are not exact.
	private static Rect Shrink(Rect area)
	{
		return new Rect(area.x + 0.1f, area.y + 0.1f, area.width - 0.2f, area.height - 0.2f);
	}
}
