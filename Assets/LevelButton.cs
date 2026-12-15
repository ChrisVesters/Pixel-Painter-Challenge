using UnityEngine;
using UnityEngine.UI;

using TMPro;

// A level on the level select screen. The picture is only shown once the level
// can be played.
public class LevelButton : MonoBehaviour
{
	private const float PICTURE_SIZE = 80;

	public Button button;
	public RawImage picture;
	public TextMeshProUGUI nameLabel;
	public TextMeshProUGUI statusLabel;
	public StarRow stars;

	private Texture2D texture;

	public void Show(string levelName, LevelData data, bool unlocked, int? bestStrokes)
	{
		nameLabel.text = levelName;
		button.interactable = unlocked;
		picture.gameObject.SetActive(unlocked);

		// The stars of the best result, which follow the limits of the level
		// if those change. Otherwise whether the level can be played.
		stars.gameObject.SetActive(bestStrokes.HasValue);
		statusLabel.gameObject.SetActive(!bestStrokes.HasValue);
		statusLabel.text = unlocked ? "New" : "Locked";
		if (bestStrokes.HasValue)
		{
			stars.Show(data.GetStars(bestStrokes.Value));
		}

		if (!unlocked)
		{
			return;
		}

		texture = TargetPreview.CreateTexture(new LevelGame(data));
		picture.texture = texture;

		// As large as possible within a square, keeping the shape of the level.
		float scale = PICTURE_SIZE / Mathf.Max(data.width, data.height);
		picture.rectTransform.sizeDelta = new Vector2(data.width, data.height) * scale;
	}

	void OnDestroy()
	{
		if (texture != null)
		{
			Destroy(texture);
		}
	}
}
