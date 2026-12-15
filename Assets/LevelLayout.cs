using UnityEngine;

// Places the grid and everything around it, and does so again when the screen
// changes, for example because a phone is rotated.
public class LevelLayout : MonoBehaviour
{
	public RenderGrid grid;
	public CanvasSetup paintButtons;

	public RectTransform undoButton;
	public RectTransform levelLabel;
	public RectTransform restartButton;
	public RectTransform preview;
	public RectTransform cellsLabel;
	public RectTransform movesLabel;
	public StrokeTrack strokeTrack;
	public RectTransform symbolsButton;
	public RectTransform levelsButton;
	public RectTransform messageLabel;
	public RectTransform endBox;

	private Vector2 screenSize;
	private Rect safeArea;

	// In LateUpdate, such that everything has been created.
	void LateUpdate()
	{
		Vector2 newScreenSize = new(Screen.width, Screen.height);
		if (newScreenSize != screenSize || Screen.safeArea != safeArea)
		{
			screenSize = newScreenSize;
			safeArea = Screen.safeArea;
			Apply(new ScreenLayout(screenSize, safeArea));
		}
	}

	public void Apply(ScreenLayout layout)
	{
		// One unit in the canvas is one unit in the world, with the center of
		// the screen as the origin of both.
		GetComponent<Canvas>().scaleFactor = layout.PixelsPerUnit;
		Camera.main.orthographicSize = Screen.height / layout.PixelsPerUnit / 2;

		grid.Place(layout.Grid);
		paintButtons.Place(layout.Bottom);

		Rect bar = layout.TopBar;
		Place(undoButton, new Vector2(bar.xMin + undoButton.rect.width / 2, bar.center.y));
		Place(levelLabel, bar.center);
		Place(restartButton, new Vector2(bar.xMax - restartButton.rect.width / 2, bar.center.y));

		Place(preview, layout.Preview.center);
		preview.sizeDelta = layout.Preview.size;

		Rect left = layout.Left;
		Rect right = layout.Right;
		Place(cellsLabel, new Vector2(left.center.x, left.yMax - cellsLabel.rect.height / 2));
		Place(levelsButton, new Vector2(left.center.x, left.yMin + levelsButton.rect.height / 2));
		Place(movesLabel, new Vector2(right.center.x, right.yMax - movesLabel.rect.height / 2));
		strokeTrack.Place(layout.Track);
		Place(symbolsButton, new Vector2(right.center.x, right.yMin + symbolsButton.rect.height / 2));

		Place(messageLabel, layout.Message.center);
		Place(endBox, layout.Bottom.center);
	}

	private static void Place(RectTransform element, Vector2 position)
	{
		element.anchoredPosition = position;
	}
}
