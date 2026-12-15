using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The first screen: every level, with the ones that can be played. Places
// everything whenever the screen size or safe area changes, like LevelLayout.
public class LevelSelect : MonoBehaviour
{
	public RectTransform title;
	public ScrollRect list;
	public LevelButton buttonPrefab;
	public SettingsPanel settings;
	public RectTransform settingsButton;

	private readonly List<LevelButton> buttons = new();

	// The level to show first, which is the one to play next.
	private int nextLevel;
	private bool scrolled = false;

	private Vector2 screenSize;
	private Rect safeArea;

	void Start()
	{
		TextAsset[] levels = LevelManager.LoadLevels();
		string[] names = levels.Select(level => level.name).ToArray();
		Progress progress = SavedProgress.Load();
		nextLevel = progress.GetNextLevel(names);

		for (int index = 0; index < levels.Length; ++index)
		{
			LevelButton button = Instantiate(buttonPrefab, list.content, false);
			button.Show(names[index], LevelData.FromJson(levels[index].text),
				progress.IsUnlocked(names, index), progress.GetBestStrokes(names[index]));

			int levelIndex = index;
			button.button.onClick.AddListener(() => LevelManager.Play(levelIndex));
			buttons.Add(button);
		}
	}

	void Update()
	{
		// The back button on Android closes the settings, or else the game.
		if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
		{
			if (settings.IsOpen)
			{
				settings.Close();
			}
			else
			{
				Application.Quit();
			}
		}
	}

	// In LateUpdate, such that the buttons have been created.
	void LateUpdate()
	{
		Vector2 newScreenSize = new(Screen.width, Screen.height);
		if (newScreenSize != screenSize || Screen.safeArea != safeArea)
		{
			screenSize = newScreenSize;
			safeArea = Screen.safeArea;
			Apply(new LevelSelectLayout(screenSize, safeArea));
		}
	}

	private void Apply(LevelSelectLayout layout)
	{
		GetComponent<Canvas>().scaleFactor = layout.PixelsPerUnit;

		title.anchoredPosition = layout.TopBar.center;
		title.sizeDelta = layout.TopBar.size;
		settingsButton.anchoredPosition = new Vector2(layout.TopBar.xMax - settingsButton.rect.width / 2, layout.TopBar.center.y);

		RectTransform listTransform = (RectTransform)list.transform;
		listTransform.anchoredPosition = layout.List.center;
		listTransform.sizeDelta = layout.List.size;

		// The content and the buttons are anchored to the top left of the list.
		float contentHeight = layout.GetContentHeight(buttons.Count);
		list.content.sizeDelta = new Vector2(layout.List.width, contentHeight);
		for (int index = 0; index < buttons.Count; ++index)
		{
			Rect area = layout.GetButton(index);
			RectTransform buttonTransform = (RectTransform)buttons[index].transform;
			buttonTransform.anchoredPosition = new Vector2(area.center.x, -area.center.y);
			buttonTransform.sizeDelta = area.size;
		}

		// Scroll the next level to the top, once. Later the player decides.
		if (!scrolled && buttons.Count > 0)
		{
			scrolled = true;
			float maxScroll = Mathf.Max(0, contentHeight - layout.List.height);
			float scroll = Mathf.Clamp(layout.GetButton(nextLevel).y, 0, maxScroll);
			list.content.anchoredPosition = new Vector2(0, scroll);
		}
	}
}
