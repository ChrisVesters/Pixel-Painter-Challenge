using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

public class ColorPicker : MonoBehaviour
{

    public const float SELECTED_SCALE = 1.25f;

    private Button button;

    public void Start()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    void Update()
    {
        bool selected = LevelManager.Instance.currentColor == button.image.color;
        float scale = selected ? SELECTED_SCALE : 1f;

        // Pulses when the tutorial points at it.
        if (LevelManager.Instance.hintColor == button.image.color)
        {
            scale *= 1 + 0.15f * (Mathf.Sin(Time.time * RenderGrid.HINT_PULSE_SPEED * 2 * Mathf.PI) + 1) / 2;
        }
        transform.localScale = Vector3.one * scale;
    }

    void HandleClick()
    {
        LevelManager.Instance.currentColor = button.image.color;
    }
}
