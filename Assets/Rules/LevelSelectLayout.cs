using System.Collections.Generic;

using UnityEngine;

// Where everything goes on the level select screen. Like in ScreenLayout, sizes
// are in units and positions are relative to the center of the screen. It uses
// the same number of pixels per unit, such that buttons and text are as large
// as on the level screen.
public class LevelSelectLayout
{
	public const float BUTTON_WIDTH = 96;
	public const float BUTTON_HEIGHT = 128;

	public const float HEADER_HEIGHT = 32;

	private const float MARGIN = 8;
	private const float SPACING = 10;

	// Extra space above the header of a pack, to separate it from the pack before.
	private const float PACK_SPACING = 16;

	public float PixelsPerUnit { get; }

	public Rect TopBar { get; }

	// The part of the screen that scrolls through the levels.
	public Rect List { get; }

	public int Columns { get; }

	public LevelSelectLayout(Vector2 screenSize, Rect safeArea)
	{
		PixelsPerUnit = new ScreenLayout(screenSize, safeArea).PixelsPerUnit;

		Rect area = new((safeArea.position - screenSize / 2) / PixelsPerUnit, safeArea.size / PixelsPerUnit);
		TopBar = new Rect(area.xMin + MARGIN, area.yMax - MARGIN - ScreenLayout.TOP_BAR_HEIGHT,
			area.width - 2 * MARGIN, ScreenLayout.TOP_BAR_HEIGHT);
		List = Rect.MinMaxRect(area.xMin + MARGIN, area.yMin, area.xMax - MARGIN, TopBar.yMin - MARGIN);
		// A little extra, for rounding errors when the buttons fit exactly.
		Columns = Mathf.Max(1, Mathf.FloorToInt((List.width + SPACING) / (BUTTON_WIDTH + SPACING) + 0.001f));
	}

	// Where the header of each pack and the button of each level go in the
	// list, for packs with these numbers of levels. Each pack starts on a new row
	// below its header. Unlike the other positions, these are relative to the top
	// left of the list's content, and y goes down.
	public LevelListPlaces PlaceLevels(IReadOnlyList<int> packSizes)
	{
		LevelListPlaces places = new();
		float rowWidth = Columns * (BUTTON_WIDTH + SPACING) - SPACING;
		float left = (List.width - rowWidth) / 2;

		float y = 0;
		foreach (int size in packSizes)
		{
			places.Headers.Add(new Rect(left, y, rowWidth, HEADER_HEIGHT));
			y += HEADER_HEIGHT + SPACING;

			for (int index = 0; index < size; ++index)
			{
				int row = index / Columns;
				int column = index % Columns;
				places.Buttons.Add(new Rect(left + column * (BUTTON_WIDTH + SPACING), y + row * (BUTTON_HEIGHT + SPACING),
					BUTTON_WIDTH, BUTTON_HEIGHT));
			}

			int rows = (size + Columns - 1) / Columns;
			y += rows * (BUTTON_HEIGHT + SPACING) + PACK_SPACING;
		}

		// Some space below the last row.
		places.Height = packSizes.Count == 0 ? 0 : y - PACK_SPACING - SPACING + MARGIN;
		return places;
	}
}

public class LevelListPlaces
{
	public List<Rect> Headers { get; } = new();
	public List<Rect> Buttons { get; } = new();

	// The height of everything in the list.
	public float Height { get; set; }
}
