using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

// Creates a paint button for each color of the level.
public class CanvasSetup : MonoBehaviour
{
    private const float MAX_BUTTON_SIZE = 50;

    private readonly List<Button> buttons = new();
    private readonly List<Image> symbols = new();

    private bool showSymbols;

    void Start()
    {
        Button paintPrefab = Resources.Load<Button>("Paint");

        foreach (Color color in LevelManager.Instance.getPaintColors())
        {
            Button paintButton = Instantiate(paintPrefab, transform, false);
            paintButton.image.color = color;
            buttons.Add(paintButton);
            symbols.Add(CreateSymbol(paintButton, color));
        }
    }

    private Image CreateSymbol(Button paintButton, Color color)
    {
        Image symbol = new GameObject("Symbol", typeof(RectTransform)).AddComponent<Image>();
        symbol.sprite = Symbols.GetTile(color).sprite;
        symbol.color = Symbols.GetContrast(color);
        symbol.raycastTarget = false;
        symbol.gameObject.SetActive(showSymbols);

        // As large as the button.
        RectTransform symbolTransform = symbol.rectTransform;
        symbolTransform.SetParent(paintButton.transform, false);
        symbolTransform.anchorMin = Vector2.zero;
        symbolTransform.anchorMax = Vector2.one;
        symbolTransform.sizeDelta = Vector2.zero;
        return symbol;
    }

    public void ShowSymbols(bool show)
    {
        showSymbols = show;
        foreach (Image symbol in symbols)
        {
            symbol.gameObject.SetActive(show);
        }
    }

    // Spreads the buttons over the width of the area. With many colors they are
    // smaller, such that the selected button still fits.
    public void Place(Rect area)
    {
        float width = area.width - MAX_BUTTON_SIZE;
        float spacing = (buttons.Count > 1) ? width / (buttons.Count - 1) : width;
        float size = Mathf.Min(MAX_BUTTON_SIZE, spacing / ColorPicker.SELECTED_SCALE);
        for (int index = 0; index < buttons.Count; index++)
        {
            float x = (buttons.Count > 1) ? spacing * index - width / 2 : 0;
            RectTransform buttonTransform = (RectTransform)buttons[index].transform;
            buttonTransform.anchoredPosition = area.center + new Vector2(x, 0);
            buttonTransform.sizeDelta = new Vector2(size, size);
        }
    }
}
