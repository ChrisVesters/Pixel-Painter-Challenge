using System.Linq;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using TMPro;

// The first screen: the title, a painting of levels painting themselves, the
// stars earned, and buttons to play on, choose a level or change the settings.
// Places everything whenever the screen size or safe area changes, like
// LevelLayout.
public class MainMenu : MonoBehaviour
{
	// The colors of the letters of the title, in turn.
	private static readonly Color[] TITLE_COLORS =
	{
		new(0.90f, 0.22f, 0.21f), new(0.98f, 0.55f, 0f), new(0.99f, 0.85f, 0.21f),
		new(0.30f, 0.69f, 0.31f), new(0.12f, 0.53f, 0.90f), new(0.56f, 0.14f, 0.67f)
	};

	public TextMeshProUGUI title;
	public MenuPainting painting;
	public RectTransform frame;
	public RectTransform stars;
	public TextMeshProUGUI starsLabel;
	public Button playButton;
	public Button levelsButton;
	public Button settingsButton;
	public SettingsPanel settings;

	private Vector2 screenSize;
	private Rect safeArea;

	void Start()
	{
		title.text = Colorize("Pixel Painter\nChallenge");

		TextAsset[] files = LevelManager.LoadLevels();
		LevelList levels = LevelManager.LoadLevelList(files);
		Progress progress = SavedProgress.Load();

		starsLabel.text = $"{levels.GetTotalStars(progress)} / {levels.Count * LevelData.MAX_STARS}";

		int next = levels.GetNextLevel(progress);
		bool started = Enumerable.Range(0, levels.Count).Any(level => progress.IsCompleted(levels.GetName(level)));
		playButton.GetComponentInChildren<TextMeshProUGUI>().text = started ? "Continue" : "Play";
		playButton.onClick.AddListener(() => LevelManager.Play(next));
		levelsButton.onClick.AddListener(() => SceneManager.LoadScene(LevelManager.LEVEL_SELECT_SCENE));

		painting.Show(levels.GetShowcaseLevels(progress).Select(level => LevelData.FromJson(files[level].text)).ToList());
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

	void LateUpdate()
	{
		Vector2 newScreenSize = new(Screen.width, Screen.height);
		if (newScreenSize != screenSize || Screen.safeArea != safeArea)
		{
			screenSize = newScreenSize;
			safeArea = Screen.safeArea;
			Apply(new MainMenuLayout(screenSize, safeArea));
		}
	}

	private void Apply(MainMenuLayout layout)
	{
		GetComponent<Canvas>().scaleFactor = layout.PixelsPerUnit;

		Place(title.rectTransform, layout.Title);
		painting.Place(layout.Painting);
		// The frame shows the whole square, so the painting does not jump around
		// when its shape changes.
		Place(frame, new Rect(layout.Painting.position - Vector2.one * 6, layout.Painting.size + Vector2.one * 12));
		Place(stars, layout.Stars);

		Button[] buttons = { playButton, levelsButton, settingsButton };
		for (int index = 0; index < buttons.Length; ++index)
		{
			Place((RectTransform)buttons[index].transform, layout.Buttons[index]);
		}
	}

	private static void Place(RectTransform element, Rect area)
	{
		element.anchoredPosition = area.center;
		element.sizeDelta = area.size;
	}

	private static string Colorize(string text)
	{
		int index = 0;
		return string.Concat(text.Select(letter => char.IsWhiteSpace(letter)
			? letter.ToString()
			: $"<color=#{ColorUtility.ToHtmlStringRGB(TITLE_COLORS[index++ % TITLE_COLORS.Length])}>{letter}</color>"));
	}
}
