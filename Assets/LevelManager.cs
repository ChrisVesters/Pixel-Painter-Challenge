using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelManager : MonoBehaviour
{
	// The editor can set this to choose the level to play.
	public const string EDITOR_LEVEL_KEY = "PixelPainter.Level";

	public const string LEVEL_SCENE = "Level";
	public const string LEVEL_SELECT_SCENE = "LevelSelect";
	public const string MAIN_MENU_SCENE = "MainMenu";

	public static LevelManager Instance { get; private set; }

	// Static, such that it is kept when the scene is loaded again.
	private static int levelIndex = 0;

	public TextMeshProUGUI levelLabel;
	public TextMeshProUGUI cellsLabel;
	public TextMeshProUGUI movesLabel;

	private TextAsset[] levels;
	private LevelList levelList;
	private LevelData levelData;

	public LevelGame game { get; private set; }
	public LevelData data => levelData;
	public Color currentColor { get; set; }

	// The paint color that the tutorial points at, if any.
	public Color? hintColor { get; set; }

	public string levelName => levels[levelIndex].name;
	// Whether the level after this one can be played, which can change by winning.
	public bool hasNext => levelIndex < levels.Length - 1 && levelList.IsUnlocked(SavedProgress.Load(), levelIndex + 1);

	// The stars still needed to open the pack of the next level, or 0 if it is
	// open or there is no next level.
	public int starsForNextPack
	{
		get
		{
			if (levelIndex >= levels.Length - 1)
			{
				return 0;
			}
			Progress progress = SavedProgress.Load();
			int pack = levelList.GetPack(levelIndex + 1);
			return levelList.IsPackOpen(progress, pack) ? 0 : levelList.Packs[pack].stars - levelList.GetTotalStars(progress);
		}
	}

	// The strokes that were used so far.
	public List<Stroke> strokes { get; } = new();

	// Called after every stroke.
	public event Action changed;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(this);
			return;
		}
		Instance = this;

		levels = LoadLevels();
		levelList = LoadLevelList(levels);
#if UNITY_EDITOR
		string editorLevel = UnityEditor.SessionState.GetString(EDITOR_LEVEL_KEY, "");
		UnityEditor.SessionState.EraseString(EDITOR_LEVEL_KEY);
		if (editorLevel != "")
		{
			levelIndex = Math.Max(0, Array.FindIndex(levels, level => level.name == editorLevel));
		}
#endif

		levelData = LevelData.FromJson(levels[levelIndex].text);
		game = new LevelGame(levelData);
		currentColor = levelData.colors[0];

		levelLabel.text = levelName;
		updateLabels();
	}

	// The levels in the order they are played, see LevelList.Sort.
	public static TextAsset[] LoadLevels()
	{
		Dictionary<string, TextAsset> levels = Resources.LoadAll<TextAsset>("Levels").ToDictionary(level => level.name);
		return LevelList.Sort(levels.Keys).Select(name => levels[name]).ToArray();
	}

	// Every level in its pack, from the files in Resources.
	public static LevelList LoadLevelList(TextAsset[] levels)
	{
		TextAsset packs = Resources.Load<TextAsset>("Packs");
		return new LevelList(
			levels.Select(level => level.name).ToArray(),
			levels.Select(level => LevelData.FromJson(level.text).stars).ToArray(),
			packs != null ? PackFile.FromJson(packs.text).packs : new LevelPack[0]);
	}

	public Color[] getPaintColors() {
		return levelData.colors;
	}

	public void paint(Outline outline)
	{
		game.Paint(outline.GetShape(), currentColor);
		strokes.Add(new Stroke
		{
			color = Array.IndexOf(levelData.colors, currentColor),
			corners = outline.Corners.ToArray()
		});
		Feedback.Play(game.State switch
		{
			LevelState.Won => FeedbackEvent.Win,
			LevelState.Lost => FeedbackEvent.Lose,
			_ => FeedbackEvent.Paint
		});
		handleChange();
	}

	public static void Play(int index)
	{
		levelIndex = index;
		SceneManager.LoadScene(LEVEL_SCENE);
	}

	public void restart()
	{
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}

	public void showLevels()
	{
		SceneManager.LoadScene(LEVEL_SELECT_SCENE);
	}

	public void next()
	{
		++levelIndex;
		restart();
	}

	private void handleChange()
	{
		// A won level is over, so this happens once.
		if (game.State == LevelState.Won)
		{
			SavedProgress.CompleteLevel(levelName, strokes.Count);
		}

		updateLabels();
		changed?.Invoke();
	}

	private void updateLabels()
	{
		cellsLabel.text = game.CorrectCells + "/" + game.TotalCells;
		// How many strokes are left before a star is lost. StrokeTrack shows the rest.
		int movesLeft = game.MovesLeftForStars;
		movesLabel.text = movesLeft == 1 ? "1 stroke left" : $"{movesLeft} strokes left";
	}
}
