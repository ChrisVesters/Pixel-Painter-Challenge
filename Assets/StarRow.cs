using UnityEngine;
using UnityEngine.UI;

// A row of star images, of which the first ones are lit.
public class StarRow : MonoBehaviour
{
	public Image[] stars;
	public static readonly Color EARNED = new(1f, 0.78f, 0.2f, 1f);
	public static readonly Color MISSING = new(1f, 1f, 1f, 0.25f);

	public Color earnedColor = EARNED;
	public Color missingColor = MISSING;

	public void Show(int count)
	{
		for (int index = 0; index < stars.Length; ++index)
		{
			stars[index].color = index < count ? earnedColor : missingColor;
		}
	}
}
