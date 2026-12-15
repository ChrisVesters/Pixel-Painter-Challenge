using UnityEngine;
using UnityEngine.UI;

// Shows the finished picture, with one pixel per cell.
public class TargetPreview : MonoBehaviour
{
	private Texture2D texture;

	void Start()
	{
		RectInt bounds = LevelManager.Instance.game.Bounds;
		texture = CreateTexture(LevelManager.Instance.game);

		GetComponent<RawImage>().texture = texture;
		GetComponent<AspectRatioFitter>().aspectRatio = (float)bounds.width / bounds.height;
	}

	// The finished picture of a level. Destroy it when it is no longer needed.
	public static Texture2D CreateTexture(LevelGame game)
	{
		RectInt bounds = game.Bounds;
		Texture2D texture = new(bounds.width, bounds.height, TextureFormat.RGBA32, false)
		{
			filterMode = FilterMode.Point,
			wrapMode = TextureWrapMode.Clamp
		};
		foreach (Vector2Int cell in bounds.allPositionsWithin)
		{
			texture.SetPixel(cell.x, cell.y, game.GetTargetColor(cell));
		}
		texture.Apply();
		return texture;
	}

	void OnDestroy()
	{
		Destroy(texture);
	}
}
