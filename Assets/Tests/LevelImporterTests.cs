using System;

using NUnit.Framework;
using UnityEngine;

public class LevelImporterTests
{
	private static readonly Color32 RED = new(255, 0, 0, 255);
	private static readonly Color32 BLUE = new(0, 0, 255, 255);
	private static readonly Color32 TRANSPARENT = new(10, 20, 30, 0);

	[Test]
	public void EveryPixelBecomesACell()
	{
		LevelData data = LevelImporter.Import(new[] { RED, RED, BLUE, RED, RED, BLUE }, 3, 2);

		Assert.AreEqual(3, data.width);
		Assert.AreEqual(2, data.height);
		CollectionAssert.AreEqual(new[] { Color.red, Color.blue }, data.colors);
		CollectionAssert.AreEqual(new[] { 0, 0, 1, 0, 0, 1 }, data.grid);
	}

	[Test]
	public void TransparentPixelsDoNotNeedPaint()
	{
		LevelGame game = new(LevelImporter.Import(new[] { RED, RED, RED, TRANSPARENT }, 2, 2));

		Assert.AreEqual(1, game.CorrectCells);
	}

	[Test]
	public void SizeIsLimited()
	{
		Assert.Throws<ArgumentException>(() => LevelImporter.Import(new[] { RED, RED }, 2, 1));
		Assert.Throws<ArgumentException>(() => LevelImporter.Import(new Color32[33 * 2], 33, 2));
	}

	[Test]
	public void NumberOfColorsIsLimited()
	{
		Color32[] pixels = new Color32[9 * 2];
		for (int index = 0; index < pixels.Length; ++index)
		{
			pixels[index] = new((byte)(index % 9), 0, 0, 255);
		}

		Assert.Throws<ArgumentException>(() => LevelImporter.Import(pixels, 9, 2));
	}

	[Test]
	public void CheckerboardIsRejected()
	{
		Assert.Throws<ArgumentException>(() => LevelImporter.Import(
			new[] { RED, BLUE, RED, BLUE, RED, BLUE, RED, BLUE, RED }, 3, 3));
	}
}
