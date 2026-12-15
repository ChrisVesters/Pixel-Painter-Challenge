using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;

// The first screen: every level in its pack, with the ones that can be played.
// Each pack has a header with its name and its stars, or the stars still needed
// to open it. Places everything whenever the screen size or safe area changes,
// like LevelLayout.
public class LevelSelect : MonoBehaviour
{
	public RectTransform title;
	public ScrollRect list;
	public LevelButton buttonPrefab;
	public Button menuButton;

	private const float HEADER_FONT_SIZE = 18;

	private readonly List<LevelButton> buttons = new();
	private readonly List<RectTransform> headers = new();
	private LevelList levels;

	// The level to show first, which is the one to play next.
	private int nextLevel;
	private bool scrolled = false;

	private Vector2 screenSize;
	private Rect safeArea;

	void Start()
	{
		menuButton.onClick.AddListener(ShowMenu);

		TextAsset[] files = LevelManager.LoadLevels();
		levels = LevelManager.LoadLevelList(files);
		Progress progress = SavedProgress.Load();
		nextLevel = levels.GetNextLevel(progress);
		int totalStars = levels.GetTotalStars(progress);

		for (int pack = 0; pack < levels.Packs.Count; ++pack)
		{
			string status = levels.IsPackOpen(progress, pack)
				? $"{levels.GetPackStars(progress, pack)}/{levels.GetMaxPackStars(pack)} stars"
				: GetStarsNeeded(levels.Packs[pack].stars - totalStars);
			headers.Add(CreateHeader(levels.Packs[pack].name, status));
		}

		for (int index = 0; index < files.Length; ++index)
		{
			LevelButton button = Instantiate(buttonPrefab, list.content, false);
			button.Show(files[index].name, LevelData.FromJson(files[index].text),
				levels.IsUnlocked(progress, index), progress.GetBestStrokes(files[index].name));

			int levelIndex = index;
			button.button.onClick.AddListener(() => LevelManager.Play(levelIndex));
			buttons.Add(button);
		}
	}

	private static void ShowMenu()
	{
		SceneManager.LoadScene(LevelManager.MAIN_MENU_SCENE);
	}

	private static string GetStarsNeeded(int stars)
	{
		return stars == 1 ? "1 more star" : $"{stars} more stars";
	}

	// A copy of the title, with the name of the pack on the left and its stars on the right.
	private RectTransform CreateHeader(string name, string status)
	{
		RectTransform header = new GameObject("Pack " + name, typeof(RectTransform)).GetComponent<RectTransform>();
		header.SetParent(list.content, false);
		header.anchorMin = header.anchorMax = new Vector2(0, 1);

		foreach ((string text, TextAlignmentOptions alignment) in new[] { (name, TextAlignmentOptions.Left), (status, TextAlignmentOptions.Right) })
		{
			TextMeshProUGUI label = Instantiate(title.GetComponent<TextMeshProUGUI>(), header, false);
			label.name = alignment == TextAlignmentOptions.Left ? "Name" : "Stars";
			label.text = text;
			label.fontSize = HEADER_FONT_SIZE;
			label.alignment = alignment;
			label.rectTransform.anchorMin = Vector2.zero;
			label.rectTransform.anchorMax = Vector2.one;
			label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
		}
		return header;
	}

	void Update()
	{
		// The back button on Android goes back to the main menu.
		if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
		{
			ShowMenu();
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
		RectTransform menu = (RectTransform)menuButton.transform;
		menu.anchoredPosition = new Vector2(layout.TopBar.xMin + menu.rect.width / 2, layout.TopBar.center.y);

		RectTransform listTransform = (RectTransform)list.transform;
		listTransform.anchoredPosition = layout.List.center;
		listTransform.sizeDelta = layout.List.size;

		// The content, the headers and the buttons are anchored to the top left of the list.
		LevelListPlaces places = layout.PlaceLevels(
			Enumerable.Range(0, levels.Packs.Count).Select(levels.GetLevelCount).ToArray());
		float contentHeight = places.Height;
		list.content.sizeDelta = new Vector2(layout.List.width, contentHeight);
		for (int index = 0; index < buttons.Count; ++index)
		{
			Place((RectTransform)buttons[index].transform, places.Buttons[index]);
		}
		for (int pack = 0; pack < headers.Count; ++pack)
		{
			Place(headers[pack], places.Headers[pack]);
		}

		// Scroll the next level to the top, once. Later the player decides.
		if (!scrolled && buttons.Count > 0)
		{
			scrolled = true;
			float maxScroll = Mathf.Max(0, contentHeight - layout.List.height);
			// With the header of the pack, if the level is the first in it.
			int pack = levels.GetPack(nextLevel);
			Rect top = nextLevel == levels.GetFirstLevel(pack) ? places.Headers[pack] : places.Buttons[nextLevel];
			float scroll = Mathf.Clamp(top.y, 0, maxScroll);
			list.content.anchoredPosition = new Vector2(0, scroll);
		}
	}

	private static void Place(RectTransform element, Rect area)
	{
		element.anchoredPosition = new Vector2(area.center.x, -area.center.y);
		element.sizeDelta = area.size;
	}
}
