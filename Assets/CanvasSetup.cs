using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

public class CanvasSetup : MonoBehaviour
{
    // Relative to the center of the canvas, which is also the center of the grid.
    // The canvas is scaled so that one canvas unit equals one world unit.
    private const int BUTTON_Y = -195;

    private const float MAX_BUTTON_SIZE = 50;

    void Start()
    {
        Canvas canvas = GetComponent<Canvas>();
        Button paintPrefab = Resources.Load<Button>("Paint");

        Color[] colors = LevelManager.Instance.getPaintColors();

        // Spread the buttons over the width of the grid. With many colors they
        // are smaller, such that the selected button still fits.
        float width = RenderGrid.SIZE - MAX_BUTTON_SIZE;
        float spacing = (colors.Length > 1) ? width / (colors.Length - 1) : width;
        float size = Mathf.Min(MAX_BUTTON_SIZE, spacing / ColorPicker.SELECTED_SCALE);
        for (int index = 0; index < colors.Length; index++)
        {
            float x = (colors.Length > 1) ? spacing * index - width / 2 : 0;
            Button paintButton = Instantiate(paintPrefab, canvas.transform, false);
            RectTransform buttonTransform = (RectTransform)paintButton.transform;
            buttonTransform.anchoredPosition = new Vector2(x, BUTTON_Y);
            buttonTransform.sizeDelta = new Vector2(size, size);
            paintButton.image.color = colors[index];
        }
    }
}
