using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.UI;

// Paints pictures of levels on the main menu, in a sweep from the bottom left
// to the top right. Not stroke by stroke: that would give the solutions away.
[RequireComponent(typeof(RawImage))]
public class MenuPainting : MonoBehaviour
{
	private const float SWEEP_DURATION = 2f;
	private const float FINISHED_PAUSE = 2.5f;

	private RawImage image;
	private Texture2D texture;
	private Rect area;
	private Vector2Int size = Vector2Int.one;

	// Starts painting these levels, in a random order, again and again.
	public void Show(IReadOnlyList<LevelData> levels)
	{
		image = GetComponent<RawImage>();
		if (levels.Count > 0)
		{
			StartCoroutine(Paint(levels));
		}
	}

	// The square to paint in. The picture keeps its shape within it.
	public void Place(Rect square)
	{
		area = square;
		float scale = Mathf.Min(square.width / size.x, square.height / size.y);
		RectTransform rect = (RectTransform)transform;
		rect.anchoredPosition = square.center;
		rect.sizeDelta = (Vector2)size * scale;
	}

	private IEnumerator Paint(IReadOnlyList<LevelData> levels)
	{
		List<LevelData> order = new();
		while (true)
		{
			if (order.Count == 0)
			{
				order = levels.OrderBy(_ => Random.value).ToList();
			}
			LevelData level = order[0];
			order.RemoveAt(0);

			Begin(level);
			yield return Sweep(level);
			yield return new WaitForSeconds(FINISHED_PAUSE);
		}
	}

	private void Begin(LevelData level)
	{
		if (texture != null)
		{
			Destroy(texture);
		}
		texture = new Texture2D(level.width, level.height, TextureFormat.RGBA32, false)
		{
			filterMode = FilterMode.Point,
			wrapMode = TextureWrapMode.Clamp
		};
		texture.SetPixels(Enumerable.Repeat(LevelGame.Unpainted, level.width * level.height).ToArray());
		texture.Apply();
		image.texture = texture;

		size = new Vector2Int(level.width, level.height);
		Place(area);
	}

	// Every cell gets its color, one diagonal after the other.
	private IEnumerator Sweep(LevelData level)
	{
		int diagonals = level.width + level.height - 1;
		float start = Time.time;
		int painted = 0;
		while (painted < diagonals)
		{
			float progress = GameSettings.Animations ? (Time.time - start) / SWEEP_DURATION : 1;
			int ready = Mathf.Min(diagonals, Mathf.FloorToInt(progress * diagonals) + 1);
			for (; painted < ready; ++painted)
			{
				for (int x = 0; x < level.width; ++x)
				{
					int y = painted - x;
					if (y >= 0 && y < level.height)
					{
						texture.SetPixel(x, y, level.colors[level.grid[y * level.width + x]]);
					}
				}
			}
			texture.Apply();
			if (painted < diagonals)
			{
				yield return null;
			}
		}
	}

	void OnDestroy()
	{
		if (texture != null)
		{
			Destroy(texture);
		}
	}
}
