using UnityEngine;
using UnityEngine.UI;

// The strokes that are left, as a bar that starts full and empties from left to
// right with every stroke, down to the limit for 1 star. A star marks each star limit: it
// is lit while the bar is above it, as that star can then still be earned.
public class StrokeTrack : MonoBehaviour
{
	private const float BAR_HEIGHT = 10;
	private const float TICK_WIDTH = 2;
	private const float STAR_SIZE = 32;

	// Room for the stars at the ends of the bar.
	private const float INSET = STAR_SIZE / 2;

	// How much of the bar changes per second.
	private const float SPEED = 2;

	public Sprite starSprite;
	public Color barColor = new(1f, 1f, 1f, 0.15f);
	public Color fillColor = new(1f, 1f, 1f, 0.85f);
	public Color tickColor = new(0.22f, 0.22f, 0.22f, 1f);

	private LevelGame game;
	private int totalMoves;
	private RectTransform fill;
	private Image[] stars;
	private float shownFraction;

	private float Fraction => (float)game.MovesLeft / totalMoves;

	void Start()
	{
		game = LevelManager.Instance.game;
		totalMoves = game.StarLimits[game.StarLimits.Count - 1];
		Build();

		shownFraction = Fraction;
		ShowFill();
		ShowStars();
		LevelManager.Instance.changed += ShowStars;
	}

	void Update()
	{
		if (shownFraction != Fraction)
		{
			shownFraction = Mathf.MoveTowards(shownFraction, Fraction, SPEED * Time.deltaTime);
			ShowFill();
		}
	}

	public void Place(Rect area)
	{
		RectTransform rectTransform = (RectTransform)transform;
		rectTransform.anchoredPosition = area.center;
		rectTransform.sizeDelta = area.size;
	}

	// Everything is anchored to a part of the bar, so it follows its size.
	private void Build()
	{
		RectTransform bar = CreateImage("Bar", transform, barColor, null).rectTransform;
		bar.anchorMin = new Vector2(0, 0.5f);
		bar.anchorMax = new Vector2(1, 0.5f);
		bar.offsetMin = new Vector2(INSET, -BAR_HEIGHT / 2);
		bar.offsetMax = new Vector2(-INSET, BAR_HEIGHT / 2);

		fill = CreateImage("Fill", bar, fillColor, null).rectTransform;
		fill.anchorMin = Vector2.zero;
		fill.anchorMax = Vector2.one;
		fill.offsetMin = fill.offsetMax = Vector2.zero;

		// One part per stroke.
		for (int moves = 1; moves < totalMoves; ++moves)
		{
			Place(CreateImage("Tick", bar, tickColor, null).rectTransform, moves, new Vector2(TICK_WIDTH, BAR_HEIGHT));
		}

		stars = new Image[game.StarLimits.Count];
		for (int index = 0; index < stars.Length; ++index)
		{
			stars[index] = CreateImage("Star " + (stars.Length - index), bar, StarRow.EARNED, starSprite);
			stars[index].preserveAspect = true;
			Place(stars[index].rectTransform, totalMoves - game.StarLimits[index], new Vector2(STAR_SIZE, STAR_SIZE));
		}
	}

	// At the point of the bar where the given number of strokes is left. The
	// bar ends at the right, so it is empty at the left.
	private void Place(RectTransform part, int movesLeft, Vector2 size)
	{
		float x = 1 - (float)movesLeft / totalMoves;
		part.anchorMin = part.anchorMax = new Vector2(x, 0.5f);
		part.anchoredPosition = Vector2.zero;
		part.sizeDelta = size;
	}

	private void ShowFill()
	{
		fill.anchorMin = new Vector2(1 - shownFraction, 0);
	}

	// The limits are for 3, 2 and 1 stars, and only the last stars that can
	// still be earned are lit.
	private void ShowStars()
	{
		for (int index = 0; index < stars.Length; ++index)
		{
			stars[index].color = game.Stars >= stars.Length - index ? StarRow.EARNED : StarRow.MISSING;
		}
	}

	private static Image CreateImage(string name, Transform parent, Color color, Sprite sprite)
	{
		Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
		image.gameObject.layer = parent.gameObject.layer;
		image.rectTransform.SetParent(parent, false);
		image.sprite = sprite;
		image.color = color;
		image.raycastTarget = false;
		return image;
	}
}
