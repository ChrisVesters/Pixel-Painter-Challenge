using System;
using System.Collections.Generic;

using UnityEngine;

// Turns the pixels of an image into a level.
public static class LevelImporter
{
	public const int MIN_SIZE = 2;
	public const int MAX_SIZE = 32;
	public const int MAX_COLORS = 8;

	// Plenty, until there is a solution to base the star limits on.
	public const int DEFAULT_MOVES = 50;

	// The pixels are from left to right and bottom to top, like in a texture.
	public static LevelData Import(Color32[] pixels, int width, int height)
	{
		if (width < MIN_SIZE || width > MAX_SIZE || height < MIN_SIZE || height > MAX_SIZE)
		{
			throw new ArgumentException($"The image is {width} by {height} pixels, "
				+ $"but both must be from {MIN_SIZE} to {MAX_SIZE}. Every pixel becomes one cell.");
		}

		List<Color> colors = new();
		int[] grid = new int[pixels.Length];
		for (int index = 0; index < pixels.Length; ++index)
		{
			Color color = ToCellColor(pixels[index]);
			int colorIndex = colors.IndexOf(color);
			if (colorIndex == -1)
			{
				colorIndex = colors.Count;
				colors.Add(color);
			}
			grid[index] = colorIndex;
		}

		if (colors.Count > MAX_COLORS)
		{
			throw new ArgumentException($"The image has {colors.Count} colors, but the maximum is {MAX_COLORS}. "
				+ "Soft edges or JPEG compression can add colors that are hard to see.");
		}

		LevelData data = new()
		{
			width = width,
			height = height,
			stars = new[] { DEFAULT_MOVES, DEFAULT_MOVES, DEFAULT_MOVES },
			colors = colors.ToArray(),
			grid = grid
		};

		if (!CanEndWithStroke(data))
		{
			throw new ArgumentException("This image can not be painted: the last stroke always leaves "
				+ "at least 3 touching cells in an L shape with the same color, and there are none.");
		}

		return data;
	}

	// Transparent pixels become cells that do not need to be painted.
	private static Color ToCellColor(Color32 pixel)
	{
		return pixel.a < 128 ? LevelGame.Unpainted : new Color32(pixel.r, pixel.g, pixel.b, 255);
	}

	// Every possible shape contains 3 cells of a square of 2 by 2. Passing this
	// check does not guarantee that there is a solution.
	private static bool CanEndWithStroke(LevelData data)
	{
		for (int y = 0; y < data.height - 1; ++y)
		{
			for (int x = 0; x < data.width - 1; ++x)
			{
				int index = y * data.width + x;
				int a = data.grid[index];
				int b = data.grid[index + 1];
				int c = data.grid[index + data.width];
				int d = data.grid[index + data.width + 1];

				if ((a == b && (a == c || a == d)) || (c == d && (c == a || c == b)))
				{
					return true;
				}
			}
		}

		return false;
	}
}
