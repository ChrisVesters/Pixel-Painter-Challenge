using UnityEngine;

// Where everything goes on a screen of any shape. All sizes are in units: the
// number of pixels per unit is as large as possible, such that everything fits.
// The positions are relative to the center of the screen.
public class ScreenLayout
{
	public const float GRID_SIZE = 312;
	public const float TOP_BAR_HEIGHT = 44;

	private const float MARGIN = 8;
	private const float MESSAGE_HEIGHT = 24;
	private const float TRACK_HEIGHT = 34;

	// Has space for the paint buttons, or for the panel at the end of the level.
	private const float BOTTOM_HEIGHT = 108;

	private const float MIN_PREVIEW_SIZE = 76;
	private const float MAX_PREVIEW_SIZE = 150;

	// The minimum width next to the preview, or next to the grid on a wide screen.
	private const float SIDE_WIDTH = 106;

	private const float FIXED_HEIGHT = TOP_BAR_HEIGHT + TRACK_HEIGHT + MESSAGE_HEIGHT + GRID_SIZE + BOTTOM_HEIGHT + 2 * MARGIN;
	private static readonly Vector2 TALL_SIZE = new(GRID_SIZE + 2 * MARGIN, FIXED_HEIGHT + MIN_PREVIEW_SIZE + MARGIN);
	private static readonly Vector2 WIDE_SIZE = new(GRID_SIZE + 2 * (SIDE_WIDTH + 2 * MARGIN), FIXED_HEIGHT);

	public float PixelsPerUnit { get; }

	// Whether the preview and the numbers are next to the grid, instead of above.
	public bool IsWide { get; }

	public Rect TopBar { get; }
	public Rect Preview { get; }

	// For the numbers and the symbols button.
	public Rect Left { get; }
	public Rect Right { get; }

	// The strokes that are left, and the star limits.
	public Rect Track { get; }

	public Rect Message { get; }
	public Rect Grid { get; }
	public Rect Bottom { get; }

	// The safe area is the part of the screen without notches and rounded
	// corners. Like the screen size, it is in pixels.
	public ScreenLayout(Vector2 screenSize, Rect safeArea)
	{
		float tallScale = GetScale(safeArea.size, TALL_SIZE);
		float wideScale = GetScale(safeArea.size, WIDE_SIZE);
		IsWide = wideScale > tallScale;
		PixelsPerUnit = Mathf.Max(tallScale, wideScale);

		Rect area = new((safeArea.position - screenSize / 2) / PixelsPerUnit, safeArea.size / PixelsPerUnit);
		float centerX = area.center.x;

		// The extra height of a tall screen first makes the preview larger, and
		// is then divided over the gaps.
		float extraHeight = area.height - (IsWide ? WIDE_SIZE : TALL_SIZE).y;
		float previewSize = IsWide
			? Mathf.Min(MAX_PREVIEW_SIZE, (area.width - GRID_SIZE) / 2 - 2 * MARGIN)
			: Mathf.Min(MAX_PREVIEW_SIZE, MIN_PREVIEW_SIZE + extraHeight, GRID_SIZE - 2 * SIDE_WIDTH);
		float gap = (extraHeight - (IsWide ? 0 : previewSize - MIN_PREVIEW_SIZE)) / 3;

		float top = area.yMax - MARGIN;
		TopBar = FromTop(centerX, ref top, GRID_SIZE, TOP_BAR_HEIGHT);
		top -= gap;

		if (!IsWide)
		{
			Preview = FromTop(centerX, ref top, previewSize, previewSize);
			float sideWidth = (GRID_SIZE - previewSize) / 2 - MARGIN;
			Left = new Rect(centerX - GRID_SIZE / 2, Preview.y, sideWidth, previewSize);
			Right = new Rect(centerX + GRID_SIZE / 2 - sideWidth, Preview.y, sideWidth, previewSize);
			top -= MARGIN;
		}
		top -= gap;

		Track = FromTop(centerX, ref top, GRID_SIZE, TRACK_HEIGHT);
		Message = FromTop(centerX, ref top, GRID_SIZE, MESSAGE_HEIGHT);
		Grid = FromTop(centerX, ref top, GRID_SIZE, GRID_SIZE);
		Bottom = new Rect(centerX - GRID_SIZE / 2, top - BOTTOM_HEIGHT, GRID_SIZE, BOTTOM_HEIGHT);

		if (IsWide)
		{
			float previewX = Grid.xMin - 2 * MARGIN - previewSize;
			Preview = new Rect(previewX, Grid.yMax - previewSize, previewSize, previewSize);
			Left = new Rect(previewX, Preview.y - MARGIN - MIN_PREVIEW_SIZE, previewSize, MIN_PREVIEW_SIZE);
			Right = new Rect(Grid.xMax + 2 * MARGIN, Grid.yMax - MIN_PREVIEW_SIZE, previewSize, MIN_PREVIEW_SIZE);
		}
	}

	private static float GetScale(Vector2 available, Vector2 needed)
	{
		return Mathf.Min(available.x / needed.x, available.y / needed.y);
	}

	// Takes a part of the given height, and moves the top below it.
	private static Rect FromTop(float centerX, ref float top, float width, float height)
	{
		top -= height;
		return new Rect(centerX - width / 2, top, width, height);
	}
}
