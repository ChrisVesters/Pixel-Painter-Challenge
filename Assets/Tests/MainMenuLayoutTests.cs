using System.Linq;

using NUnit.Framework;
using UnityEngine;

public class MainMenuLayoutTests
{
	// Width and height, and the unsafe area at the left, right, bottom and top.
	[TestCase(1179, 2556, 0, 0, 102, 177, TestName = "Phone")]
	[TestCase(750, 1334, 0, 0, 0, 40, TestName = "Small phone")]
	[TestCase(1620, 2160, 0, 0, 40, 48, TestName = "Tablet")]
	[TestCase(1920, 1080, 0, 0, 0, 0, TestName = "Desktop")]
	public void EverythingFitsWithoutOverlapping(int width, int height, int left, int right, int bottom, int top)
	{
		Rect safeArea = Rect.MinMaxRect(left, bottom, width - right, height - top);
		MainMenuLayout layout = new(new Vector2(width, height), safeArea);

		Rect[] parts = new[] { layout.Title, layout.Painting, layout.Stars }.Concat(layout.Buttons).ToArray();
		for (int index = 0; index < parts.Length; ++index)
		{
			Vector2 min = parts[index].min * layout.PixelsPerUnit + new Vector2(width, height) / 2;
			Vector2 max = parts[index].max * layout.PixelsPerUnit + new Vector2(width, height) / 2;
			Assert.GreaterOrEqual(min.x, safeArea.xMin - 0.1f, $"Part {index}");
			Assert.GreaterOrEqual(min.y, safeArea.yMin - 0.1f, $"Part {index}");
			Assert.LessOrEqual(max.x, safeArea.xMax + 0.1f, $"Part {index}");
			Assert.LessOrEqual(max.y, safeArea.yMax + 0.1f, $"Part {index}");

			for (int other = 0; other < index; ++other)
			{
				Assert.IsFalse(parts[index].Overlaps(parts[other]), $"Parts {other} and {index} overlap");
			}
		}
	}

	[Test]
	public void PaintingIsALargeSquareOnAPhone()
	{
		MainMenuLayout layout = new(new Vector2(1179, 2556), Rect.MinMaxRect(0, 102, 1179, 2379));

		Assert.AreEqual(layout.Painting.width, layout.Painting.height);
		// As wide as the screen allows, which on a phone is less than the most.
		Assert.Greater(layout.Painting.width, 250);
		Assert.LessOrEqual(layout.Painting.width, MainMenuLayout.MAX_PAINTING_SIZE);
	}

	[Test]
	public void ButtonsAreFromTopToBottom()
	{
		MainMenuLayout layout = new(new Vector2(1179, 2556), Rect.MinMaxRect(0, 102, 1179, 2379));

		Assert.Greater(layout.Buttons[0].y, layout.Buttons[1].y);
		Assert.Greater(layout.Buttons[1].y, layout.Buttons[2].y);
		Assert.Greater(layout.Stars.y, layout.Buttons[0].yMax);
	}
}
