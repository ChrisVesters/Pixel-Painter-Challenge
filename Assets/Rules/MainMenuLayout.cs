using UnityEngine;

// Where everything goes on the main menu: the title at the top, the buttons at
// the bottom with the stars above them, and in between a painting as large as
// fits. Like the other layouts, sizes are in units and positions are relative
// to the center of the screen, with the pixels per unit of the level screen.
public class MainMenuLayout
{
	// Two lines of the title, at font size 44 with the lines a bit closer.
	public const float TITLE_HEIGHT = 96;
	public const float STARS_HEIGHT = 32;
	public const float BUTTON_WIDTH = 220;
	public const float BUTTON_HEIGHT = 52;
	public const float MAX_PAINTING_SIZE = 320;
	public const int BUTTON_COUNT = 3;

	private const float MARGIN = 16;
	private const float SPACING = 12;

	public float PixelsPerUnit { get; }
	public Rect Title { get; }

	// A square, in which the painting keeps its shape. Empty if there is no room.
	public Rect Painting { get; }
	public Rect Stars { get; }

	// From top to bottom.
	public Rect[] Buttons { get; } = new Rect[BUTTON_COUNT];

	public MainMenuLayout(Vector2 screenSize, Rect safeArea)
	{
		PixelsPerUnit = new ScreenLayout(screenSize, safeArea).PixelsPerUnit;
		Rect area = new((safeArea.position - screenSize / 2) / PixelsPerUnit, safeArea.size / PixelsPerUnit);
		float width = Mathf.Min(BUTTON_WIDTH, area.width - 2 * MARGIN);

		Title = new Rect(area.xMin + MARGIN, area.yMax - MARGIN - TITLE_HEIGHT, area.width - 2 * MARGIN, TITLE_HEIGHT);

		float y = area.yMin + MARGIN;
		for (int index = BUTTON_COUNT - 1; index >= 0; --index)
		{
			Buttons[index] = new Rect(area.center.x - width / 2, y, width, BUTTON_HEIGHT);
			y += BUTTON_HEIGHT + SPACING;
		}

		Stars = new Rect(area.center.x - width / 2, y, width, STARS_HEIGHT);

		float bottom = Stars.yMax + SPACING;
		float top = Title.yMin - SPACING;
		float size = Mathf.Max(0, Mathf.Min(MAX_PAINTING_SIZE, top - bottom, area.width - 2 * MARGIN));
		Painting = new Rect(area.center.x - size / 2, (top + bottom) / 2 - size / 2, size, size);
	}
}
