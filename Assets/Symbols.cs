using System;
using System.Linq;

using UnityEngine;
using UnityEngine.Tilemaps;

// The symbols that tell the colors of a level apart without seeing the color.
public static class Symbols
{
	private static Tile[] tiles;

	// There are as many symbols as a level can have colors.
	public static Tile GetTile(Color color)
	{
		if (tiles == null || tiles.Length == 0)
		{
			tiles = Resources.LoadAll<Tile>("Symbols")
				.OrderBy(tile => tile.name, StringComparer.Ordinal)
				.ToArray();
		}

		int index = Array.IndexOf(LevelManager.Instance.getPaintColors(), color);
		return tiles[index % tiles.Length];
	}

	// Black or white, whichever is easier to see on the color.
	public static Color GetContrast(Color color)
	{
		float brightness = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
		return brightness > 0.5f ? Color.black : Color.white;
	}
}
