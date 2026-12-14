using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

public class CanvasSetup : MonoBehaviour
{
    // Relative to the center of the canvas, which is also the center of the grid.
    // The canvas is scaled so that one canvas unit equals one world unit.
    private const int BUTTON_Y = -195;

    void Start()
    {
        Canvas canvas = GetComponent<Canvas>();
        Button paintPrefab = Resources.Load<Button>("Paint");

        // TODO: get rid of magic numbers.
        int gridWidth = LevelManager.Instance.game.Bounds.width * 26;
        float width = gridWidth - 50;

        Color[] colors = LevelManager.Instance.getPaintColors();
        for (int index = 0; index < colors.Length; index++)
        {
            float x = (colors.Length > 1) ? (width / (colors.Length - 1)) * index - width / 2 : 0;
            Button paintButton = Instantiate(paintPrefab, canvas.transform, false);
            ((RectTransform)paintButton.transform).anchoredPosition = new Vector2(x, BUTTON_Y);
            paintButton.image.color = colors[index];
        }
    }
}
