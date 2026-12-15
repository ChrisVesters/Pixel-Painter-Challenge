using UnityEngine;

// Where everything goes on the level select screen. Like in ScreenLayout, sizes
// are in units and positions are relative to the center of the screen. It uses
// the same number of pixels per unit, such that buttons and text are as large
// as on the level screen.
public class LevelSelectLayout
{
	public const float BUTTON_WIDTH = 96;
	public const float BUTTON_HEIGHT = 128;

	private const float MARGIN = 8;
	private const float SPACING = 10;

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

	// The height of everything in the list, with some space below the last row.
	public float GetContentHeight(int count)
	{
		int rows = (count + Columns - 1) / Columns;
		return rows == 0 ? 0 : rows * (BUTTON_HEIGHT + SPACING) - SPACING + MARGIN;
	}

	// The place of a button in the list. Unlike the other positions, this is
	// relative to the top left of the list's content, and y goes down.
	public Rect GetButton(int index)
	{
		int row = index / Columns;
		int column = index % Columns;
		float rowWidth = Columns * (BUTTON_WIDTH + SPACING) - SPACING;
		float x = (List.width - rowWidth) / 2 + column * (BUTTON_WIDTH + SPACING);
		return new Rect(x, row * (BUTTON_HEIGHT + SPACING), BUTTON_WIDTH, BUTTON_HEIGHT);
	}
}
