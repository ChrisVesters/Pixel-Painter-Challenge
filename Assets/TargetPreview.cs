using UnityEngine;
using UnityEngine.UI;

// Shows the finished picture, with one pixel per cell.
public class TargetPreview : MonoBehaviour
{
	private Texture2D texture;

	void Start()
	{
		RectInt bounds = LevelManager.Instance.game.Bounds;
		texture = new Texture2D(bounds.width, bounds.height, TextureFormat.RGBA32, false)
		{
			filterMode = FilterMode.Point,
			wrapMode = TextureWrapMode.Clamp
		};
		foreach (Vector2Int cell in bounds.allPositionsWithin)
		{
			texture.SetPixel(cell.x, cell.y, LevelManager.Instance.game.GetTargetColor(cell));
		}
		texture.Apply();

		GetComponent<RawImage>().texture = texture;
		GetComponent<AspectRatioFitter>().aspectRatio = (float)bounds.width / bounds.height;
	}

	void OnDestroy()
	{
		Destroy(texture);
	}
}
