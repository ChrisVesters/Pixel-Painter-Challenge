using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

public class ColorPicker : MonoBehaviour
{

    private const float SELECTED_SCALE = 1.25f;

    private Button button;

    public void Start()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleClick);
    }

    void Update()
    {
        bool selected = LevelManager.Instance.currentColor == button.image.color;
        transform.localScale = Vector3.one * (selected ? SELECTED_SCALE : 1f);
    }

    void HandleClick()
    {
        LevelManager.Instance.currentColor = button.image.color;
    }
}
